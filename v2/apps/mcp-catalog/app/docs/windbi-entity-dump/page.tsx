import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { SiteFrame } from '../../../components/SiteFrame';
import { CopyScriptButton } from './CopyScriptButton';

export const runtime = 'nodejs';
export const dynamic = 'force-dynamic';

export const metadata = {
  title: 'WindBI entity dump — Priority MCP',
  description:
    'Dump a Priority entity and every connected trigger into one file from WindBI, on SaaS or a traditional install, then commit that file to private git.',
};

function loadScript(): string {
  return readFileSync(join(process.cwd(), 'content', 'windbi-entity-dump.sql'), 'utf8');
}

export default function WindbiEntityDumpPage() {
  const script = loadScript();
  return (
    <SiteFrame host="priority-mcp.ntsa.uk" tagline="Priority MCP" github="https://github.com/SimonBarnett/priority-mcp">
      <p className="eyebrow">Docs</p>
      <h1>WindBI entity dump</h1>
      <p>
        This procedure is an alternative to installing <strong>airc</strong>. It runs inside{' '}
        <strong>WindBI</strong> (Priority → Tools → Run Entity, or the <code>windbi</code> entity).
        WindBI is on Priority SaaS and on a traditional on-prem system, so the same script works
        where you cannot install a console service on the host.
      </p>

      <h2>What it does</h2>
      <p>
        The first two lines name one entity (<code>:ENAME</code>) and its type (<code>:TYPE</code>:
        {' '}<code>P</code> procedure, <code>R</code> report, <code>F</code> form). The sample is
        procedure <code>ZMER_WWWSHOWSERIAL</code>. Change those two lines to the entity you want,
        then run the procedure in WindBI.
      </p>
      <p>
        WindBI looks up that row in <code>EXEC</code> and walks the connected dictionary with a
        linked <code>STACK2</code> (at most 5000 entities, each visited once):
      </p>
      <ul>
        <li>
          <strong>Forms</strong> — title, parents, subforms, form joins, form columns, the backing
          table and its columns, form triggers (<code>FORMTRIGTEXT</code>), and column triggers (
          <code>FORMCLTRIGTEXT</code>). Child forms, joined forms, parent forms, and include forms
          (<code>INCFORM</code>) are queued and dumped the same way.
        </li>
        <li>
          <strong>Procedures, reports, and other actions</strong> — parameters (
          <code>PROGPARAM</code>), step text (<code>PROGRAMSTEXT</code>), report column text and
          columns, entities each step calls, menu buttons, and any form or column trigger text on
          that entity. Lines whose text is <code>/* skip */</code> are left out. Called programs
          are queued and dumped too.
        </li>
      </ul>
      <p>
        Each section is appended with <code>ASCII ADDTO</code> to one file,{' '}
        <code>../../tmp/&lt;ENAME&gt;-&lt;TYPE&gt;.txt</code> (for the sample,{' '}
        <code>../../tmp/ZMER_WWWSHOWSERIAL-P.txt</code>). Relative to WindBI that is the Priority
        system <code>tmp</code> folder. The file ends with <code>=== done ===</code>.{' '}
        <code>=== link failed ===</code> means the temporary stack table could not be linked.
      </p>

      <h2>Private git</h2>
      <p>
        The procedure does not call GitHub. It writes that one text file. Commit the file into the
        customer&apos;s <strong>private</strong> git repository (the repo for that customer or job).
        A later run of the same entity replaces the file; the commit diff is the change across the
        whole walk.
      </p>
      <p>
        That is the review set. The designer shows one trigger at a time. This file holds every
        form trigger, column trigger, procedure step, report column, include, and called entity the
        walk reached, so a review or a diff covers the whole entity in one place.
      </p>

      <h2>Script</h2>
      <p>
        <CopyScriptButton script={script} />
      </p>
      <pre className="script">{script}</pre>
    </SiteFrame>
  );
}
