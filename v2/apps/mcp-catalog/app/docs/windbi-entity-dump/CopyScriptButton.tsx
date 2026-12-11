'use client';

import { useState } from 'react';

export function CopyScriptButton({ script }: { script: string }) {
  const [label, setLabel] = useState('Copy script');

  async function copy() {
    try {
      await navigator.clipboard.writeText(script);
      setLabel('Copied');
    } catch {
      setLabel('Copy failed');
    }
    window.setTimeout(() => setLabel('Copy script'), 2000);
  }

  return (
    <button type="button" className="btn btn-primary copy-script" onClick={copy}>
      {label}
    </button>
  );
}
