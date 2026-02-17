import { NavLink } from 'react-router-dom';
import { BookOpen, Search, LayoutDashboard, Upload, PanelLeftClose, PanelLeftOpen } from 'lucide-react';

const navItems = [
  { to: '/', label: 'Dashboard', icon: LayoutDashboard },
  { to: '/books', label: 'Books', icon: BookOpen },
  { to: '/upload', label: 'Upload', icon: Upload },
  { to: '/search', label: 'Search', icon: Search },
];

interface SidebarProps {
  expanded: boolean;
  onToggle: () => void;
}

export default function Sidebar({ expanded, onToggle }: SidebarProps) {
  return (
    <aside
      style={{ width: expanded ? 260 : 68 }}
      className="fixed left-0 top-0 bottom-0 bg-gradient-to-b from-[#4a3728] to-[#3a2a1c] border-r border-[#6b5240]/30 flex flex-col z-20 transition-[width] duration-300 ease-in-out overflow-hidden shadow-xl"
    >
      {/* Header */}
      <div
        style={{ paddingTop: 24, paddingBottom: 24, marginBottom: 20 }}
        className={`border-b border-[#6b5240]/30 flex items-center ${
          expanded ? 'px-5 justify-between' : 'px-0 justify-center'
        }`}
      >
        {expanded ? (
          <>
            <NavLink to="/" className="flex items-center gap-3 no-underline">
              <div className="w-10 h-10 bg-gradient-to-br from-[#d4a574] to-[#b8895a] rounded-xl flex items-center justify-center shrink-0 shadow-md">
                <BookOpen className="w-5 h-5 text-white" />
              </div>
              <span className="text-3xl font-bold text-white tracking-tight whitespace-nowrap">
                MindReader
              </span>
            </NavLink>
            <button
              onClick={onToggle}
              className="w-9 h-9 flex items-center justify-center rounded-lg text-[#b8a58e] hover:text-white hover:bg-[#5c4333]/80 transition-all cursor-pointer shrink-0"
              aria-label="Collapse sidebar"
            >
              <PanelLeftClose className="w-[18px] h-[18px]" />
            </button>
          </>
        ) : (
          <button
            onClick={onToggle}
            className="w-10 h-10 flex items-center justify-center rounded-xl text-[#b8a58e] hover:text-white hover:bg-[#5c4333]/80 transition-all cursor-pointer"
            aria-label="Expand sidebar"
          >
            <PanelLeftOpen className="w-5 h-5" />
          </button>
        )}
      </div>

      {/* Nav */}
      <nav
        style={{ padding: expanded ? '24px 20px' : '24px 14px' }}
        className="flex-1 flex flex-col gap-5"
      >
        {navItems.map(({ to, label, icon: Icon }) => (
          <NavLink
            key={to}
            to={to}
            end={to === '/'}
            title={expanded ? undefined : label}
            className={({ isActive }) =>
              `flex items-center rounded-xl font-medium transition-all no-underline ${
                expanded
                  ? 'gap-4 py-3.5 text-lg'
                  : 'justify-center py-3.5'
              } ${
                isActive
                  ? 'bg-[#d4a574]/20 text-[#e8c9a4] shadow-sm shadow-[#d4a574]/10'
                  : 'text-[#b8a58e] hover:text-[#f0e6d6] hover:bg-[#5c4333]/60'
              }`
            }
          >
            <Icon style={{ marginLeft: expanded ? 8 : 0 }} className="w-6 h-6 shrink-0" />
            {expanded && <span className="whitespace-nowrap">{label}</span>}
          </NavLink>
        ))}
      </nav>

      {/* Footer */}
      {expanded && (
        <div className="px-6 py-4 border-t border-[#6b5240]/30 text-xs text-[#8b7860] whitespace-nowrap">
          MindReader v1.0
        </div>
      )}
    </aside>
  );
}
