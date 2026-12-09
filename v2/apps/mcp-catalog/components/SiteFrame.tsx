import type { ReactNode } from 'react';

const HOME = 'https://bob.ntsa.uk/assets/nav/home.svg';
const DOWNLOADS = 'https://bob.ntsa.uk/assets/nav/downloads.svg';
const GITHUB = 'https://bob.ntsa.uk/assets/agents/github-mark.png';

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
          <a href="https://bob.ntsa.uk/" aria-label="Home">
            <img src={HOME} alt="Home" width={22} height={22} />
          </a>
          <a href="https://bob.ntsa.uk/downloads" aria-label="Downloads">
            <img src={DOWNLOADS} alt="Downloads" width={22} height={22} />
          </a>
          <a href={props.github} aria-label="Git repository">
            <img src={GITHUB} alt="GitHub" width={22} height={22} />
          </a>
        </nav>
      </header>
      {props.children}
    </div>
  );
}
