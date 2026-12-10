'use client';

import { useEffect, useId } from 'react';

export function Mermaid({ chart, title }: { chart: string; title: string }) {
  const id = useId().replace(/:/g, '');
  useEffect(() => {
    let cancelled = false;
    const w = window as unknown as { mermaid?: { initialize: (o: object) => void; run: (o: object) => Promise<void> } };
    function draw() {
      if (cancelled || !w.mermaid) return;
      w.mermaid.initialize({ startOnLoad: false, securityLevel: 'strict', theme: 'neutral' });
      void w.mermaid.run({ nodes: [document.getElementById(id)] });
    }
    if (w.mermaid) draw();
    else {
      const s = document.createElement('script');
      s.src = 'https://cdn.jsdelivr.net/npm/mermaid@11/dist/mermaid.min.js';
      s.onload = draw;
      document.head.appendChild(s);
    }
    return () => { cancelled = true; };
  }, [id, chart]);
  return <pre id={id} className="mermaid" aria-label={title}>{chart}</pre>;
}
