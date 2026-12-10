import { getSkill, listSkills, readRunnerFile, type SkillRecord } from './catalog';
import { catalogPublicOrigin } from './public-origin';
import {
  areaForSkill,
  catalogSkillIdsInArea,
  getDagIndex,
  getDagNode,
  getRequiredSkillIds,
  getSkillDagPage,
  listDagAreas,
  resolveSkills,
} from './skill-dag';

const PROTOCOL = '2024-11-05';
const SERVER = { name: 'Priority MCP', version: '1.2.0' };

const TOOLS = [
  {
    name: 'list_catalog',
    description:
      'List catalog areas, or the skills in one area. Omit area for the area index (small). Pass area (for example programming or service-desk) for that area only. Do not expect every skill in one call. This host does not compile Priority forms.',
    inputSchema: {
      type: 'object',
      properties: {
        area: {
          type: 'string',
          description: 'Topic id from the area index, such as programming, hours, or service-desk',
        },
      },
      additionalProperties: false,
    },
  },
  {
    name: 'get_skill',
    description:
      'Return one skill leaflet plus DAG links: topic, required skill ids, and the list_catalog call for that area. JSON: name, title, version, skillMd, required[], topic, links. Pass name.',
    inputSchema: {
      type: 'object',
      properties: { name: { type: 'string', description: 'Skill folder / meta.name' } },
      additionalProperties: false,
    },
  },
  {
    name: 'get_instance_schema',
    description: 'JSON Schema for the user-owned instance allowlist (no secrets).',
    inputSchema: {
      type: 'object',
      properties: { name: { type: 'string' } },
      additionalProperties: false,
    },
  },
  {
    name: 'get_runner_files',
    description:
      'Manifest of portable runner files for a skill. Optional path returns one file body. Does not execute prepare.',
    inputSchema: {
      type: 'object',
      properties: {
        name: { type: 'string' },
        path: { type: 'string', description: 'Relative path under runner/' },
      },
      additionalProperties: false,
    },
  },
  {
    name: 'resolve_skills',
    description:
      'Bounded skills DAG resolve for a task (same contract as Resolve-SkillDag.ps1). Returns scored skills and lessons within maxLessons/maxSkills/maxBytes. Prefer this over get_skill_dag.',
    inputSchema: {
      type: 'object',
      properties: {
        task: { type: 'string', description: 'Natural-language task or query' },
        maxLessons: { type: 'number' },
        maxSkills: { type: 'number' },
        maxBytes: { type: 'number' },
        allowLarge: { type: 'boolean' },
      },
      required: ['task'],
      additionalProperties: false,
    },
  },
  {
    name: 'get_dag_index',
    description:
      'Skills DAG by area. Default scope=areas returns topic hubs and links only. Pass area for catalog skill ids in that topic. scope=full is the audit index and is large; agents should not use it for normal work.',
    inputSchema: {
      type: 'object',
      properties: {
        scope: { type: 'string', description: 'areas (default), or full for the audit index' },
        area: { type: 'string', description: 'Topic id. Returns catalog skill ids in that area.' },
      },
      additionalProperties: false,
    },
  },
  {
    name: 'get_dag_node',
    description: 'One DAG node by id, with incident edges.',
    inputSchema: {
      type: 'object',
      properties: { id: { type: 'string', description: 'Node id (e.g. skill:priority-formprep)' } },
      required: ['id'],
      additionalProperties: false,
    },
  },
  {
    name: 'get_skill_dag',
    description:
      'Page through the full skills DAG for audits. Prefer resolve_skills for normal agent work. cursor is a numeric offset string from the previous page.',
    inputSchema: {
      type: 'object',
      properties: {
        cursor: { type: 'string', description: 'Opaque offset from previous nextCursor' },
        pageSize: { type: 'number', description: '1..200, default 50' },
      },
      additionalProperties: false,
    },
  },
];

function textResult(text: string) {
  return { content: [{ type: 'text', text }] };
}

function jsonResult(obj: unknown) {
  return textResult(JSON.stringify(obj, null, 2));
}

function needSkill(name?: string): { ok: true; skill: SkillRecord } | { ok: false; error: string } {
  const skill = getSkill(name);
  if (skill) return { ok: true, skill };
  const all = listSkills();
  if (!name && all.length > 1) {
    return { ok: false, error: 'name required. Call list_catalog for areas, then list_catalog with area.' };
  }
  return { ok: false, error: `unknown skill '${name || ''}'` };
}

function inferredArea(id: string): string {
  try {
    const topic = areaForSkill(id);
    if (topic) return topic;
  } catch {
    /* DAG not synced; fall through to the name. */
  }
  if (id.startsWith('priority-service-desk-')) return 'service-desk';
  if (id.startsWith('priority-hours-')) return 'hours';
  if (id.startsWith('priority-uat-')) return 'uat';
  if (id === 'priority-skill-dag') return 'loader';
  if (
    /^priority-(wcf|saas|form|procedure|shell|sql|dictionary|odata|sdk|winhtml|format|create-table|version-revision)/.test(
      id,
    )
  ) {
    return 'programming';
  }
  return 'other';
}

type AreaRow = ReturnType<typeof listDagAreas>[number];

function areasForCatalog(): AreaRow[] {
  let seeded: AreaRow[] = [];
  try {
    seeded = listDagAreas();
  } catch {
    seeded = [];
  }
  const byId = new Map<string, AreaRow>();
  for (const area of seeded) {
    byId.set(area.id, { ...area, skillCount: 0 });
  }
  for (const skill of listSkills()) {
    const id = inferredArea(skill.id);
    if (!byId.has(id)) {
      byId.set(id, {
        id,
        title: id,
        skillCount: 0,
        lessonCount: 0,
        links: {
          skills: { tool: 'list_catalog', area: id },
          resolve: { tool: 'resolve_skills', task: id },
        },
      });
    }
    const row = byId.get(id)!;
    row.skillCount += 1;
  }
  return [...byId.values()]
    .filter((area) => area.skillCount > 0 || area.lessonCount > 0)
    .sort((a, b) => a.id.localeCompare(b.id));
}

function briefDescription(value: unknown): string {
  const text = String(value || '').replace(/\s+/g, ' ').trim();
  return text.length > 160 ? `${text.slice(0, 157)}...` : text;
}

function skillRow(s: SkillRecord) {
  return {
    name: s.id,
    title: s.meta.title,
    description: briefDescription(s.meta.description),
    version: s.meta.version,
    runnerFileCount: s.runnerFiles.length,
    links: { skill: { tool: 'get_skill', name: s.id } },
  };
}

function callTool(name: string, args: Record<string, unknown> | undefined, origin: string) {
  const a = args || {};
  const skillName = typeof a.name === 'string' ? a.name : undefined;

  if (name === 'list_catalog') {
    const area = typeof a.area === 'string' ? a.area.trim() : '';
    const base = {
      host: origin,
      execute: 'local — user instances.json + CredMan; this MCP does not prepare forms',
      addSkill: 'add apps/mcp-catalog/catalog/<name>/meta.json + SKILL.md',
    };
    if (!area) {
      return jsonResult({
        ...base,
        how: 'Pass area to list that area. For a task, call resolve_skills instead of loading every skill.',
        areas: areasForCatalog(),
      });
    }
    const key = area.replace(/^topic:/, '').toLowerCase();
    const skills = listSkills()
      .filter((s) => inferredArea(s.id).toLowerCase() === key)
      .map(skillRow);
    return jsonResult({
      ...base,
      area: area.replace(/^topic:/, ''),
      skills,
      links: {
        back: { tool: 'list_catalog' },
        resolve: { tool: 'resolve_skills', task: area },
      },
    });
  }

  if (name === 'get_skill') {
    const got = needSkill(skillName);
    if (!got.ok) return { isError: true, ...textResult(got.error) };
    let required: string[] = [];
    let topic: string | null = null;
    try {
      required = getRequiredSkillIds(got.skill.id);
      const node = getDagNode('skill:' + got.skill.id);
      if (node.ok) topic = typeof node.node.topic === 'string' ? node.node.topic : null;
    } catch {
      required = [];
      topic = null;
    }
    if (!topic) topic = inferredArea(got.skill.id);
    return jsonResult({
      name: got.skill.id,
      title: got.skill.meta.title,
      version: got.skill.meta.version,
      skillMd: got.skill.skillMd,
      required,
      topic,
      links: {
        area: topic ? { tool: 'list_catalog', area: topic } : { tool: 'list_catalog' },
        required: required.map((id) => ({ tool: 'get_skill', name: id })),
        node: { tool: 'get_dag_node', id: `skill:${got.skill.id}` },
      },
    });
  }

  if (name === 'get_instance_schema') {
    const got = needSkill(skillName);
    if (!got.ok) return { isError: true, ...textResult(got.error) };
    if (!got.skill.schema) return { isError: true, ...textResult('no instance-schema.json') };
    return jsonResult(got.skill.schema);
  }

  if (name === 'get_runner_files') {
    const got = needSkill(skillName);
    if (!got.ok) return { isError: true, ...textResult(got.error) };
    const rel = typeof a.path === 'string' ? a.path : '';
    if (rel) {
      const body = readRunnerFile(got.skill, rel);
      if (body === null) return { isError: true, ...textResult('file not found') };
      return textResult(body);
    }
    return jsonResult({
      skill: got.skill.id,
      files: got.skill.runnerFiles,
      hint: 'call again with path to fetch one file',
    });
  }

  if (name === 'resolve_skills') {
    const task = typeof a.task === 'string' ? a.task : '';
    if (!task.trim()) return { isError: true, ...textResult('task required') };
    try {
      return jsonResult(
        resolveSkills(task, {
          maxLessons: typeof a.maxLessons === 'number' ? a.maxLessons : undefined,
          maxSkills: typeof a.maxSkills === 'number' ? a.maxSkills : undefined,
          maxBytes: typeof a.maxBytes === 'number' ? a.maxBytes : undefined,
          allowLarge: Boolean(a.allowLarge),
        }),
      );
    } catch (e) {
      const msg = e instanceof Error ? e.message : String(e);
      return { isError: true, ...textResult(msg) };
    }
  }

  if (name === 'get_dag_index') {
    const scope = typeof a.scope === 'string' ? a.scope.trim().toLowerCase() : 'areas';
    const area = typeof a.area === 'string' ? a.area.trim() : '';
    try {
      if (area) {
        const ids = catalogSkillIdsInArea(area);
        return jsonResult({
          scope: 'area',
          area: area.replace(/^topic:/, ''),
          skillIds: ids,
          links: {
            skills: { tool: 'list_catalog', area },
            back: { tool: 'get_dag_index' },
          },
        });
      }
      if (scope === 'full') {
        return jsonResult({ scope: 'full', ...getDagIndex() });
      }
      return jsonResult({
        scope: 'areas',
        note: 'Area hubs only. Pass area for skill ids, or scope=full for the audit index.',
        areas: listDagAreas(),
      });
    } catch (e) {
      const msg = e instanceof Error ? e.message : String(e);
      return { isError: true, ...textResult(msg) };
    }
  }

  if (name === 'get_dag_node') {
    const id = typeof a.id === 'string' ? a.id : '';
    if (!id.trim()) return { isError: true, ...textResult('id required') };
    try {
      const got = getDagNode(id);
      if (!got.ok) return { isError: true, ...textResult(got.error) };
      return jsonResult(got);
    } catch (e) {
      const msg = e instanceof Error ? e.message : String(e);
      return { isError: true, ...textResult(msg) };
    }
  }

  if (name === 'get_skill_dag') {
    const cursor = typeof a.cursor === 'string' ? a.cursor : undefined;
    const pageSize = typeof a.pageSize === 'number' ? a.pageSize : undefined;
    try {
      const page = getSkillDagPage(cursor, pageSize);
      if (page.ok === false) return { isError: true, ...textResult(String(page.error)) };
      return jsonResult(page);
    } catch (e) {
      const msg = e instanceof Error ? e.message : String(e);
      return { isError: true, ...textResult(msg) };
    }
  }

  return { isError: true, ...textResult(`unknown tool ${name}`) };
}

export function handleMcp(body: unknown, origin = catalogPublicOrigin()): unknown {
  const msg = body as { jsonrpc?: string; id?: unknown; method?: string; params?: Record<string, unknown> };
  if (!msg || msg.jsonrpc !== '2.0' || !msg.method) {
    return { jsonrpc: '2.0', id: msg && msg.id, error: { code: -32600, message: 'invalid request' } };
  }

  const id = msg.id;
  const method = msg.method;
  const params = msg.params || {};

  if (method === 'initialize') {
    return {
      jsonrpc: '2.0',
      id,
      result: {
        protocolVersion: PROTOCOL,
        capabilities: { tools: {}, resources: {} },
        serverInfo: SERVER,
        instructions:
          'Catalog is split by area. Call list_catalog with no arguments for area links, then list_catalog with area, then get_skill for one leaflet. For a task, call resolve_skills. get_dag_index defaults to areas; scope=full and get_skill_dag are audits. Prepare forms locally. Do not expect prepare_form on this host.',
      },
    };
  }
  if (method === 'notifications/initialized' || method === 'initialized') {
    return null;
  }
  if (method === 'ping') {
    return { jsonrpc: '2.0', id, result: {} };
  }
  if (method === 'tools/list') {
    return { jsonrpc: '2.0', id, result: { tools: TOOLS } };
  }
  if (method === 'tools/call') {
    const tool = String(params.name || '');
    const args = (params.arguments || {}) as Record<string, unknown>;
    const result = callTool(tool, args, origin);
    return { jsonrpc: '2.0', id, result };
  }
  if (method === 'resources/list') {
    const resources = listSkills().map((s) => ({
      uri: `skill://${s.id}`,
      name: s.meta.title,
      mimeType: 'text/markdown',
    }));
    return { jsonrpc: '2.0', id, result: { resources } };
  }
  if (method === 'resources/read') {
    const uri = String(params.uri || '');
    const m = uri.match(/^skill:\/\/([^/]+)$/);
    const skill = m ? getSkill(m[1]) : null;
    if (!skill) {
      return { jsonrpc: '2.0', id, error: { code: -32002, message: 'unknown resource' } };
    }
    return {
      jsonrpc: '2.0',
      id,
      result: {
        contents: [{ uri, mimeType: 'text/markdown', text: skill.skillMd }],
      },
    };
  }

  return { jsonrpc: '2.0', id, error: { code: -32601, message: `method not found: ${method}` } };
}

export const corsHeaders: Record<string, string> = {
  'Access-Control-Allow-Origin': '*',
  'Access-Control-Allow-Headers': 'content-type, mcp-session-id, mcp-protocol-version',
  'Access-Control-Allow-Methods': 'GET, POST, OPTIONS',
};
