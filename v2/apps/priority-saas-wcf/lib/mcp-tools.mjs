/**
 * FR #857: MCP tool schemas + thin-cli invoke (same JSON contract as priority-wcf.mjs).
 */
import fs from 'node:fs';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import {
  defaultInstancesPath,
  readAllowlist,
  selectInstance,
} from './allowlist.mjs';

const APP_ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const CLI_BIN = path.join(APP_ROOT, 'bin', 'priority-wcf.mjs');
const CATALOG_SKILL = path.resolve(
  APP_ROOT,
  '..',
  'mcp-catalog',
  'catalog',
  'priority-saas-wcf',
  'SKILL.md',
);

const SECRET_KEY_RE = /(pass|password|pwd|secret|token|authorization)/i;
const ALLOWLIST_PATH_KEYS = new Set(['tokenfile', 'passwordfile']);

export const WCF_MCP_TOOLS = [
  {
    name: 'list_instances',
    description:
      'User-owned Priority SaaS WCF allowlist (no secrets). Empty file: stop and ask the user to copy instances.example.json.',
    inputSchema: { type: 'object', properties: {}, additionalProperties: false },
  },
  {
    name: 'wcf_prepare',
    description: 'Thin CLI: prepare form|procedure|report|interface. Same stdout JSON as priority-wcf.mjs.',
    inputSchema: {
      type: 'object',
      required: ['instance_id', 'kind', 'name'],
      properties: {
        instance_id: { type: 'string' },
        kind: { type: 'string', enum: ['form', 'procedure', 'report', 'interface'] },
        name: { type: 'string', description: 'Priority ENAME' },
        dry_run: { type: 'boolean', description: 'Resolve verb without login (recommended for planning).' },
      },
      additionalProperties: false,
    },
  },
  {
    name: 'wcf_form',
    description: 'Thin CLI: form start|rows|columns|set|save|subform|new|delete|action.',
    inputSchema: {
      type: 'object',
      required: ['instance_id', 'action'],
      properties: {
        instance_id: { type: 'string' },
        action: {
          type: 'string',
          enum: ['start', 'rows', 'columns', 'set', 'save', 'subform', 'new', 'delete', 'action'],
        },
        form: { type: 'string' },
        subform: { type: 'string' },
        filter: { type: 'string', description: 'JSON filter string' },
        fields: { type: 'string', description: 'JSON fields string' },
        fields_file: { type: 'string' },
        confirm: { type: 'boolean' },
        dry_run: { type: 'boolean' },
      },
      additionalProperties: false,
    },
  },
  {
    name: 'wcf_proc',
    description: 'Thin CLI: proc start|continue|text|inputs.',
    inputSchema: {
      type: 'object',
      required: ['instance_id', 'action'],
      properties: {
        instance_id: { type: 'string' },
        action: { type: 'string', enum: ['start', 'continue', 'text', 'inputs'] },
        name: { type: 'string' },
        from_file: { type: 'string' },
        inputs_file: { type: 'string' },
        option: { type: 'string' },
        dry_run: { type: 'boolean' },
      },
      additionalProperties: false,
    },
  },
  {
    name: 'wcf_table',
    description: 'Thin CLI: table exists|columns|create|column_add.',
    inputSchema: {
      type: 'object',
      required: ['instance_id', 'action'],
      properties: {
        instance_id: { type: 'string' },
        action: { type: 'string', enum: ['exists', 'columns', 'create', 'column_add'] },
        name: { type: 'string' },
        column: { type: 'string' },
        type: { type: 'string' },
        title: { type: 'string' },
        request_file: { type: 'string' },
        dry_run: { type: 'boolean' },
      },
      additionalProperties: false,
    },
  },
  {
    name: 'wcf_interface',
    description: 'Thin CLI: interface list|run|map_set.',
    inputSchema: {
      type: 'object',
      required: ['instance_id', 'action'],
      properties: {
        instance_id: { type: 'string' },
        action: { type: 'string', enum: ['list', 'run', 'map_set'] },
        name: { type: 'string' },
        inputs_file: { type: 'string' },
        fields_file: { type: 'string' },
        dry_run: { type: 'boolean' },
      },
      additionalProperties: false,
    },
  },
  {
    name: 'get_skill',
    description: 'priority-saas-wcf SKILL.md (catalog leaflet).',
    inputSchema: { type: 'object', properties: {}, additionalProperties: false },
  },
];

export function cliBinPath() {
  return CLI_BIN;
}

export function skillMarkdownPath() {
  return CATALOG_SKILL;
}

function instancesFile() {
  return defaultInstancesPath();
}

export function publicInstance(row) {
  const out = {
    id: row.id,
    title: row.title || '',
    host: row.host,
    tenant: row.tenant,
    company: row.company,
    user: row.user,
    allowLive: !!row.allowLive,
    auth: row.auth || '',
  };
  if (row.credentialTarget) out.credentialTarget = row.credentialTarget;
  return out;
}

function pushFlag(argv, flag, value) {
  if (value === undefined || value === null || value === '') return;
  if (typeof value === 'boolean') {
    if (value) argv.push(flag);
    return;
  }
  argv.push(flag, String(value));
}

function baseArgv(instance_id, dry_run, instancesPath) {
  const argv = ['--instance', String(instance_id)];
  if (instancesPath) argv.push('--instances', instancesPath);
  if (dry_run) argv.push('--dry-run');
  return argv;
}

export function argvForTool(name, args = {}) {
  const instancesPath = instancesFile();
  const dry = !!args.dry_run;
  const inst = String(args.instance_id || '');

  if (name === 'wcf_prepare') {
    const kind = String(args.kind || '');
    return ['prepare', kind, ...baseArgv(inst, dry, instancesPath), '--name', String(args.name || '')];
  }
  if (name === 'wcf_form') {
    const argv = ['form', String(args.action || ''), ...baseArgv(inst, dry, instancesPath)];
    pushFlag(argv, '--form', args.form);
    pushFlag(argv, '--subform', args.subform);
    pushFlag(argv, '--filter', args.filter);
    pushFlag(argv, '--fields', args.fields);
    pushFlag(argv, '--fields-file', args.fields_file);
    if (args.confirm) argv.push('--confirm');
    return argv;
  }
  if (name === 'wcf_proc') {
    const action = String(args.action || '');
    const argv = ['proc', action, ...baseArgv(inst, dry, instancesPath)];
    pushFlag(argv, '--name', args.name);
    pushFlag(argv, '--from', args.from_file);
    pushFlag(argv, '--inputs', args.inputs_file);
    pushFlag(argv, '--option', args.option);
    return argv;
  }
  if (name === 'wcf_table') {
    const action = String(args.action || '');
    if (action === 'column_add') {
      const argv = ['table', 'column', 'add', ...baseArgv(inst, dry, instancesPath)];
      pushFlag(argv, '--name', args.name);
      pushFlag(argv, '--column', args.column);
      pushFlag(argv, '--type', args.type);
      pushFlag(argv, '--title', args.title);
      return argv;
    }
    const argv = ['table', action, ...baseArgv(inst, dry, instancesPath)];
    pushFlag(argv, '--name', args.name);
    pushFlag(argv, '--request', args.request_file);
    return argv;
  }
  if (name === 'wcf_interface') {
    const action = String(args.action || '');
    if (action === 'map_set') {
      const argv = ['interface', 'map', 'set', ...baseArgv(inst, dry, instancesPath)];
      pushFlag(argv, '--name', args.name);
      pushFlag(argv, '--fields-file', args.fields_file);
      return argv;
    }
    const argv = ['interface', action, ...baseArgv(inst, dry, instancesPath)];
    pushFlag(argv, '--name', args.name);
    pushFlag(argv, '--inputs', args.inputs_file);
    return argv;
  }
  return null;
}

export function lastJsonLine(stdout) {
  const lines = String(stdout || '')
    .trim()
    .split(/\r?\n/)
    .filter(Boolean);
  for (let i = lines.length - 1; i >= 0; i -= 1) {
    const line = lines[i].trim();
    if (line.startsWith('{')) {
      return JSON.parse(line);
    }
  }
  return null;
}

export function runWcfCli(argv, { env = process.env, cwd = APP_ROOT } = {}) {
  const run = spawnSync(process.execPath, [CLI_BIN, ...argv], {
    encoding: 'utf8',
    cwd,
    env,
  });
  const doc = lastJsonLine(run.stdout);
  return {
    exitCode: run.status,
    stdout: run.stdout,
    stderr: run.stderr,
    body: doc,
  };
}

export function callWcfMcpTool(name, args = {}) {
  if (name === 'get_skill') {
    const p = skillMarkdownPath();
    if (!fs.existsSync(p)) {
      return { ok: false, reason: 'skill_missing', path: p };
    }
    return { ok: true, skillMd: fs.readFileSync(p, 'utf8') };
  }
  if (name === 'list_instances') {
    const allow = readAllowlist();
    if (!allow.ok) {
      return {
        ok: true,
        path: allow.path || instancesFile(),
        count: 0,
        instances: [],
        hint: allow.reason || 'no_instances_file',
      };
    }
    return {
      ok: true,
      path: allow.path,
      count: allow.instances.length,
      instances: allow.instances.map(publicInstance),
    };
  }

  const verbTools = new Set([
    'wcf_prepare',
    'wcf_form',
    'wcf_proc',
    'wcf_table',
    'wcf_interface',
  ]);
  if (!verbTools.has(name)) {
    return { ok: false, reason: 'unknown_tool', name };
  }
  if (!args.instance_id) {
    return { ok: false, reason: 'instance_id_required' };
  }

  const allow = readAllowlist();
  const picked = selectInstance(allow, args.instance_id);
  if (!picked.ok && !args.dry_run) {
    return {
      ok: false,
      reason: picked.reason || 'instance_unknown',
      instanceId: args.instance_id,
    };
  }

  const argv = argvForTool(name, args);
  if (!argv) return { ok: false, reason: 'argv_build_failed' };

  for (const [k, v] of Object.entries(args)) {
    if (v == null) continue;
    if (SECRET_KEY_RE.test(k) && !ALLOWLIST_PATH_KEYS.has(k.toLowerCase())) {
      return { ok: false, reason: 'secret_arg_forbidden', key: k };
    }
  }

  const run = runWcfCli(argv);
  if (run.body && typeof run.body === 'object') {
    return { ok: run.body.ok !== false, exitCode: run.exitCode, argv, ...run.body };
  }
  return {
    ok: false,
    reason: 'cli_no_json',
    exitCode: run.exitCode,
    argv,
    stderr: String(run.stderr || '').slice(0, 1500),
    stdout: String(run.stdout || '').slice(0, 1500),
  };
}