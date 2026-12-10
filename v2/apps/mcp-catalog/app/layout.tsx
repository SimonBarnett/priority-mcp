import type { ReactNode } from 'react';
import './globals.css';

export const metadata = {
  title: 'priority-mcp.ntsa.uk — Priority MCP',
  description: 'Priority MCP public skill catalog (plan-mcp.ntsa.uk document formatting).',
  icons: { icon: [{ url: '/favicon.ico', type: 'image/x-icon' }] },
};

export default function RootLayout({ children }: { children: ReactNode }) {
  return (
    <html lang="en">
      <body>{children}</body>
    </html>
  );
}
