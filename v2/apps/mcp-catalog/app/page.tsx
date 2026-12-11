import { headers } from 'next/headers';
import { Mermaid } from '../components/Mermaid';
import { SiteFrame } from '../components/SiteFrame';
import { SkillGroups } from '../components/SkillGroups';
import { listSkills } from '../lib/catalog';
import { catalogPublicOrigin } from '../lib/public-origin';
import { resolvePriorityAgentDownload } from '../lib/priority-agent-download';
import {
  TRAINING_EXPLAINER_BODY,
  TRAINING_EXPLAINER_POINTS,
  TRAINING_EXPLAINER_TITLE,
} from '../lib/training-explainer';

export const runtime = 'nodejs';
export const dynamic = 'force-dynamic';

const FLOW = `flowchart LR
  grab[Grab a skill] --> allow[User allowlist]
  allow --> run[Run on that instance]`;

function groupOf(id: string): string {
  if (id.includes('service-desk')) return 'Service desk';
  if (id.includes('hours')) return 'Hours';
  if (id.includes('form') || id.includes('procedure') || id.includes('shell') || id.startsWith('prepare-all')) return 'Forms and procedures';
  if (id.includes('uat')) return 'UAT';
  if (id.startsWith('priority-ops')) return 'Operations';
  if (id.startsWith('priority-mcp') || id.includes('customer-setup') || id.includes('skill-dag')) return 'Catalog and setup';
  return 'Platform and health';
}

export default async function Home() {
  const requestHeaders = headers();
  const origin = catalogPublicOrigin({
    host: requestHeaders.get('host'),
    forwardedHost: requestHeaders.get('x-forwarded-host'),
    proto: requestHeaders.get('x-forwarded-proto'),
  });
  const skills = listSkills();
  let agentDownload: Awaited<ReturnType<typeof resolvePriorityAgentDownload>> = null;
  try {
    agentDownload = await resolvePriorityAgentDownload();
  } catch {
    agentDownload = null;
  }
  return (
    <SiteFrame host="priority-mcp.ntsa.uk" tagline="Priority MCP" github="https://github.com/SimonBarnett/priority-mcp">
      <section className="hero">
        <div className="hero-copy">
          <div className="eyebrow">Priority MCP</div>
          <div className="with-logo">
            <img src="https://bob.ntsa.uk/assets/agents/priority.ico" alt="" width={48} height={48} />
            <h1>Priority MCP</h1>
          </div>
          <p className="lede">
            Agents grab a skill here, then run it against instances the user allowlisted. This host
            does not compile forms and cannot see on-prem SQL.
          </p>
          <div className="actions">
            <a className="btn btn-gold" href="https://bob.ntsa.uk/downloads">Downloads</a>
            <a className="btn btn-ghost" href="/docs/windbi-entity-dump">WindBI entity dump</a>
            {agentDownload ? (
              <a className="btn btn-primary" href={agentDownload.exeUrl}>
                Priority Agent{agentDownload.versionLabel ? ` v${agentDownload.versionLabel}` : ''}
              </a>
            ) : null}
            <a className="btn btn-ghost" href="https://github.com/SimonBarnett/priority-mcp">GitHub</a>
          </div>
        </div>
        <aside className="hero-panel">
          <h2>MCP</h2>
          <p>Connect an MCP client to:</p>
          <pre>{`${origin}/mcp`}</pre>
          <p>One JSON-RPC object per POST, protocol 2024-11-05. No stdio and no long-lived event stream.</p>
        </aside>
      </section>
      <div className="section-title"><h2>How a skill is used</h2><span>High level</span></div>
      <Mermaid title="Priority skill flow" chart={FLOW} />
      <div className="section-title"><h2 id="training-explainer-heading">{TRAINING_EXPLAINER_TITLE}</h2></div>
      <p>{TRAINING_EXPLAINER_BODY}</p>
      <ul>
        {TRAINING_EXPLAINER_POINTS.map((point) => (
          <li key={point}>{point}</li>
        ))}
      </ul>
      <div className="section-title"><h2>Skills ({skills.length})</h2><span>By category</span></div>
      <SkillGroups
        skills={skills}
        groupOf={groupOf}
        order={['Catalog and setup', 'Forms and procedures', 'Hours', 'Operations', 'Service desk', 'UAT', 'Platform and health']}
      />
      <div className="section-title"><h2>Execute plane</h2></div>
      <p>
        User file <code>%USERPROFILE%\.priority-formprep\instances.json</code>. Passwords stay in
        CredMan. Local plugins prepare forms, compile and install shells, and call OData. This host
        does not run them.
      </p>
      <h3>Hard rules</h3>
      <ul>
        <li>Never SQL-flip UPD=N.</li>
        <li>Success = UPD=N and LASTPREPDATE advanced.</li>
        <li>Never invent a WCF URL; only user-listed instance ids.</li>
      </ul>
      <div className="section-title"><h2>Docs</h2></div>
      <p>
        <a href="/docs/windbi-entity-dump">WindBI entity dump</a> — one file of every connected
        trigger, from WindBI on SaaS or a traditional install, committed to private git.
      </p>
      <div className="section-title"><h2>Downloads</h2></div>
      <p>
        The Priority Agent installer is on <a href="https://bob.ntsa.uk/downloads">bob.ntsa.uk/downloads</a>.
      </p>
    </SiteFrame>
  );
}
