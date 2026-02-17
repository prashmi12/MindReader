import { Outlet } from 'react-router-dom';
import { useState } from 'react';
import Sidebar from './Sidebar';

export default function Layout() {
  const [sidebarExpanded, setSidebarExpanded] = useState(true);

  return (
    <div className="min-h-screen">
      <Sidebar expanded={sidebarExpanded} onToggle={() => setSidebarExpanded((v) => !v)} />

      {/* Main area — adjusts margin based on sidebar width */}
      <div
        style={{ marginLeft: sidebarExpanded ? 260 : 68 }}
        className="transition-[margin] duration-300 ease-in-out min-h-screen"
      >
        <main style={{ padding: '32px 40px 40px 40px' }} className="w-full min-w-0 overflow-x-hidden">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
