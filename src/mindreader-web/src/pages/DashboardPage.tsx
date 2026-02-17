import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  BarChart,
  Bar,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  ResponsiveContainer,
  PieChart,
  Pie,
  Cell,
  AreaChart,
  Area,
} from 'recharts';
import {
  BookOpen,
  FileText,
  Layers,
  CheckCircle,
  AlertCircle,
  Clock,
  Zap,
} from 'lucide-react';
import { getBooks } from '../services/api';
import type { BookDto } from '../types';
import { BookProcessingStatus } from '../types';
import { formatFileSize } from '../utils/format';
import LoadingSpinner from '../components/LoadingSpinner';
import ErrorAlert from '../components/ErrorAlert';

const PIE_COLORS = ['#8b6b4a', '#5a8a5e', '#c49a3c', '#c0564f', '#a07850', '#4a8a8a', '#b86b7a'];

export default function DashboardPage() {
  const [books, setBooks] = useState<BookDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    getBooks()
      .then((res) => setBooks(res.books))
      .catch(() => setError('Failed to load dashboard data.'))
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <LoadingSpinner message="Loading dashboard..." />;
  if (error) return <ErrorAlert message={error} />;

  // ── Metrics ──
  const totalBooks = books.length;
  const totalChunks = books.reduce((s, b) => s + b.chunkCount, 0);
  const totalSize = books.reduce((s, b) => s + b.fileSizeBytes, 0);
  const completedBooks = books.filter(
    (b) => b.processingStatus === BookProcessingStatus.Completed
  ).length;
  const failedBooks = books.filter(
    (b) => b.processingStatus === BookProcessingStatus.Failed
  ).length;
  const pendingBooks = totalBooks - completedBooks - failedBooks;

  // ── Chart: books by file type ──
  const fileTypeCounts = books.reduce<Record<string, number>>((acc, b) => {
    const ft = b.fileType.toUpperCase();
    acc[ft] = (acc[ft] || 0) + 1;
    return acc;
  }, {});
  const fileTypeData = Object.entries(fileTypeCounts).map(([name, value]) => ({ name, value }));

  // ── Chart: processing status ──
  const statusCounts: Record<string, number> = {};
  books.forEach((b) => {
    const label = b.status;
    statusCounts[label] = (statusCounts[label] || 0) + 1;
  });
  const statusData = Object.entries(statusCounts).map(([name, value]) => ({ name, value }));

  // ── Chart: chunks per book (top 10) ──
  const chunkData = [...books]
    .sort((a, b) => b.chunkCount - a.chunkCount)
    .slice(0, 10)
    .map((b) => ({
      name: b.title.length > 20 ? b.title.slice(0, 20) + '…' : b.title,
      chunks: b.chunkCount,
      pages: b.totalPages,
    }));

  // ── Chart: pages per book (top 10) ──
  const pagesData = [...books]
    .sort((a, b) => b.totalPages - a.totalPages)
    .slice(0, 10)
    .map((b) => ({
      name: b.title.length > 20 ? b.title.slice(0, 20) + '…' : b.title,
      pages: b.totalPages,
    }));

  // ── Chart: genre distribution ──
  const genreCounts: Record<string, number> = {};
  books.forEach((b) => {
    const genre = b.genre || 'Uncategorized';
    genreCounts[genre] = (genreCounts[genre] || 0) + 1;
  });
  const genreData = Object.entries(genreCounts).map(([name, value]) => ({ name, value }));

  // ── Chart: uploads over time ──
  const uploadsByMonth: Record<string, number> = {};
  books.forEach((b) => {
    const date = b.uploadedAt ?? b.createdAt;
    const key = new Date(date).toLocaleDateString('en-US', { year: 'numeric', month: 'short' });
    uploadsByMonth[key] = (uploadsByMonth[key] || 0) + 1;
  });
  const uploadTimelineData = Object.entries(uploadsByMonth).map(([month, count]) => ({
    month,
    books: count,
  }));

  return (
    <div>
      <div style={{ marginBottom: 32 }}>
        <h1 className="text-2xl font-bold text-[#2d1f14]">Dashboard</h1>
        <p className="text-sm text-[#8b7355] mt-1">Overview of your MindReader library</p>
      </div>

      {/* Stat cards */}
      <div className="grid grid-cols-2 lg:grid-cols-4" style={{ gap: 16, marginBottom: 32 }}>
        {[
          {
            label: 'Total Books',
            value: totalBooks,
            icon: BookOpen,
            color: 'text-[#8b6b4a]',
            bg: 'bg-[#8b6b4a]/10',
          },
          {
            label: 'Total Chunks',
            value: totalChunks.toLocaleString(),
            icon: Layers,
            color: 'text-[#4a8a8a]',
            bg: 'bg-[#4a8a8a]/10',
          },
          {
            label: 'Library Size',
            value: formatFileSize(totalSize),
            icon: FileText,
            color: 'text-[#a07850]',
            bg: 'bg-[#a07850]/10',
          },
          {
            label: 'Ready to Search',
            value: completedBooks,
            icon: CheckCircle,
            color: 'text-[#5a8a5e]',
            bg: 'bg-[#5a8a5e]/10',
          },
        ].map(({ label, value, icon: Icon, color, bg }) => (
          <div
            key={label}
            className="bg-white/80 border border-[#d4c4a8]/60 rounded-xl p-5"
          >
            <div className="flex items-center justify-between mb-3">
              <span className="text-xs text-[#a08b6e] uppercase tracking-wide">{label}</span>
              <div className={`w-8 h-8 ${bg} rounded-lg flex items-center justify-center`}>
                <Icon className={`w-4 h-4 ${color}`} />
              </div>
            </div>
            <p className="text-2xl font-bold text-[#2d1f14]">{value}</p>
          </div>
        ))}
      </div>

      {/* Status row */}
      <div className="grid grid-cols-3" style={{ gap: 16, marginBottom: 32 }}>
        <div className="bg-white/80 border border-[#d4c4a8]/60 rounded-xl p-4 flex items-center gap-3">
          <CheckCircle className="w-5 h-5 text-[#5a8a5e]" />
          <div>
            <p className="text-lg font-bold text-[#2d1f14]">{completedBooks}</p>
            <p className="text-xs text-[#a08b6e]">Completed</p>
          </div>
        </div>
        <div className="bg-white/80 border border-[#d4c4a8]/60 rounded-xl p-4 flex items-center gap-3">
          <Clock className="w-5 h-5 text-amber-500" />
          <div>
            <p className="text-lg font-bold text-[#2d1f14]">{pendingBooks}</p>
            <p className="text-xs text-[#a08b6e]">Pending</p>
          </div>
        </div>
        <div className="bg-white/80 border border-[#d4c4a8]/60 rounded-xl p-4 flex items-center gap-3">
          <AlertCircle className="w-5 h-5 text-red-500" />
          <div>
            <p className="text-lg font-bold text-[#2d1f14]">{failedBooks}</p>
            <p className="text-xs text-[#a08b6e]">Failed</p>
          </div>
        </div>
      </div>

      {totalBooks === 0 ? (
        <div className="text-center py-20 bg-white/60 rounded-xl border border-[#d4c4a8]/60">
          <Zap className="w-12 h-12 text-[#c4b090] mx-auto mb-4" />
          <h3 className="text-lg text-[#5c3d2e] font-medium">No data yet</h3>
          <p className="text-sm text-[#a08b6e] mt-1">
            Upload some books to see charts and insights.
          </p>
          <Link
            to="/upload"
            className="inline-block mt-4 px-4 py-2 bg-[#8b6b4a] hover:bg-[#725639] text-white text-sm rounded-lg no-underline"
          >
            Upload a Book
          </Link>
        </div>
      ) : (
        <div className="grid grid-cols-1 lg:grid-cols-2" style={{ gap: 24 }}>
          {/* Chunks per book */}
          <div className="bg-white/80 border border-[#d4c4a8]/60 rounded-xl p-5">
            <h3 className="text-sm font-semibold text-[#2d1f14] mb-4">Chunks per Book</h3>
            <ResponsiveContainer width="100%" height={280}>
              <BarChart data={chunkData} layout="vertical">
                <CartesianGrid strokeDasharray="3 3" stroke="#d4c4a8" />
                <XAxis type="number" tick={{ fill: '#8b7355', fontSize: 12 }} />
                <YAxis
                  type="category"
                  dataKey="name"
                  width={120}
                  tick={{ fill: '#8b7355', fontSize: 11 }}
                />
                <Tooltip
                  contentStyle={{
                    background: '#fff8f0',
                    border: '1px solid #d4c4a8',
                    borderRadius: 8,
                    color: '#3d2b1f',
                  }}
                />
                <Bar dataKey="chunks" fill="#8b6b4a" radius={[0, 4, 4, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </div>

          {/* Processing status pie */}
          <div className="bg-white/80 border border-[#d4c4a8]/60 rounded-xl p-5">
            <h3 className="text-sm font-semibold text-[#2d1f14] mb-4">Processing Status</h3>
            <ResponsiveContainer width="100%" height={280}>
              <PieChart>
                <Pie
                  data={statusData}
                  cx="50%"
                  cy="50%"
                  innerRadius={60}
                  outerRadius={100}
                  paddingAngle={3}
                  dataKey="value"
                  label={({ name, percent }) =>
                    `${name} ${(percent * 100).toFixed(0)}%`
                  }
                >
                  {statusData.map((_, idx) => (
                    <Cell key={idx} fill={PIE_COLORS[idx % PIE_COLORS.length]} />
                  ))}
                </Pie>
                <Tooltip
                  contentStyle={{
                    background: '#fff8f0',
                    border: '1px solid #d4c4a8',
                    borderRadius: 8,
                    color: '#3d2b1f',
                  }}
                />
              </PieChart>
            </ResponsiveContainer>
          </div>

          {/* Pages per book */}
          <div className="bg-white/80 border border-[#d4c4a8]/60 rounded-xl p-5">
            <h3 className="text-sm font-semibold text-[#2d1f14] mb-4">Pages per Book</h3>
            <ResponsiveContainer width="100%" height={280}>
              <BarChart data={pagesData}>
                <CartesianGrid strokeDasharray="3 3" stroke="#d4c4a8" />
                <XAxis
                  dataKey="name"
                  tick={{ fill: '#8b7355', fontSize: 10 }}
                  angle={-30}
                  textAnchor="end"
                  height={60}
                />
                <YAxis tick={{ fill: '#8b7355', fontSize: 12 }} />
                <Tooltip
                  contentStyle={{
                    background: '#fff8f0',
                    border: '1px solid #d4c4a8',
                    borderRadius: 8,
                    color: '#3d2b1f',
                  }}
                />
                <Bar dataKey="pages" fill="#a0845c" radius={[4, 4, 0, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </div>

          {/* Genre distribution */}
          <div className="bg-white/80 border border-[#d4c4a8]/60 rounded-xl p-5">
            <h3 className="text-sm font-semibold text-[#2d1f14] mb-4">Genre Distribution</h3>
            <ResponsiveContainer width="100%" height={280}>
              <PieChart>
                <Pie
                  data={genreData}
                  cx="50%"
                  cy="50%"
                  outerRadius={100}
                  dataKey="value"
                  label={({ name, percent }) =>
                    `${name} ${(percent * 100).toFixed(0)}%`
                  }
                >
                  {genreData.map((_, idx) => (
                    <Cell key={idx} fill={PIE_COLORS[idx % PIE_COLORS.length]} />
                  ))}
                </Pie>
                <Tooltip
                  contentStyle={{
                    background: '#fff8f0',
                    border: '1px solid #d4c4a8',
                    borderRadius: 8,
                    color: '#3d2b1f',
                  }}
                />
              </PieChart>
            </ResponsiveContainer>
          </div>

          {/* Upload timeline */}
          {uploadTimelineData.length > 1 && (
            <div className="bg-white/80 border border-[#d4c4a8]/60 rounded-xl p-5 lg:col-span-2">
              <h3 className="text-sm font-semibold text-[#2d1f14] mb-4">Upload Timeline</h3>
              <ResponsiveContainer width="100%" height={240}>
                <AreaChart data={uploadTimelineData}>
                  <CartesianGrid strokeDasharray="3 3" stroke="#d4c4a8" />
                  <XAxis dataKey="month" tick={{ fill: '#8b7355', fontSize: 12 }} />
                  <YAxis tick={{ fill: '#8b7355', fontSize: 12 }} allowDecimals={false} />
                  <Tooltip
                    contentStyle={{
                      background: '#fff8f0',
                      border: '1px solid #d4c4a8',
                      borderRadius: 8,
                      color: '#3d2b1f',
                    }}
                  />
                  <Area
                    type="monotone"
                    dataKey="books"
                    stroke="#8b6b4a"
                    fill="#8b6b4a"
                    fillOpacity={0.15}
                    strokeWidth={2}
                  />
                </AreaChart>
              </ResponsiveContainer>
            </div>
          )}

          {/* File type distribution */}
          {fileTypeData.length > 0 && (
            <div className="bg-white/80 border border-[#d4c4a8]/60 rounded-xl p-5 lg:col-span-2">
              <h3 className="text-sm font-semibold text-[#2d1f14] mb-4">File Type Distribution</h3>
              <div className="flex items-center gap-6">
                {fileTypeData.map(({ name, value }, idx) => (
                  <div key={name} className="flex items-center gap-2">
                    <div
                      className="w-3 h-3 rounded-full"
                      style={{ backgroundColor: PIE_COLORS[idx % PIE_COLORS.length] }}
                    />
                    <span className="text-sm text-[#5c3d2e]">
                      {name}: <span className="font-semibold text-[#2d1f14]">{value}</span>
                    </span>
                  </div>
                ))}
              </div>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
