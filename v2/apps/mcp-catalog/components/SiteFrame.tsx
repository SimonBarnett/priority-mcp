import type { ReactNode } from 'react';

const NAV = [
  { href: 'https://bob.ntsa.uk/', label: 'Fleet' },
  { href: 'https://bob.ntsa.uk/downloads', label: 'Downloads' },
  { href: 'https://bob.ntsa.uk/jeeves/commands', label: 'Commands' },
  { href: 'https://bob.ntsa.uk/jeeves', label: 'Jeeves' },
  { href: 'https://priority-mcp.ntsa.uk/', label: 'Priority MCP' },
  { href: 'https://plan-mcp.ntsa.uk/', label: 'Plan Agent' },
  { href: 'https://jeeves-mcp.ntsa.uk/', label: 'Jeeves MCP' },
  { href: 'https://bob-mcp.ntsa.uk/', label: 'Bob MCP' },
];

export function SiteFrame(props: {
  host: string;
  tagline: string;
  github: string;
  children: ReactNode;
}) {
  return (
    <div className="shell">
      <header className="site-header">
        <a className="brand" href="/">
          <img className="brand-logo" src="https://bob.ntsa.uk/jeeves/assets/ntsa-gut-logo.png" alt="NTSA" width={36} height={36} />
          <span className="brand-text">
            <strong>{props.host}</strong>
            <span>{props.tagline}</span>
          </span>
        </a>
        <nav className="nav" aria-label="Primary">
          <a href="/" aria-current="page">Home</a>
          {NAV.map((item) => (
            <a key={item.href} href={item.href}>{item.label}</a>
          ))}
          <a className="git-mark" href={props.github} aria-label="Git repository"><img src="https://bob.ntsa.uk/assets/agents/github-mark.png" alt="" width={20} height={20} /></a>
        </nav>
      </header>
      {props.children}
    </div>
  );
}
