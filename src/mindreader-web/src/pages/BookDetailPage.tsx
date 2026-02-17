import { useEffect, useState } from 'react';
import { useParams, useNavigate, Link } from 'react-router-dom';
import {
  ArrowLeft,
  Play,
  Zap,
  Trash2,
  FileText,
  Loader2,
  ChevronDown,
  ChevronUp,
} from 'lucide-react';
import { getBookById, getBookChunks, processBook, embedBook, deleteBook } from '../services/api';
import type { BookDto, BookChunkDto } from '../types';
import { BookProcessingStatus } from '../types';
import StatusBadge from '../components/StatusBadge';
import LoadingSpinner from '../components/LoadingSpinner';
import ErrorAlert from '../components/ErrorAlert';
import { formatFileSize, formatDate } from '../utils/format';

export default function BookDetailPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();

  const [book, setBook] = useState<BookDto | null>(null);
  const [chunks, setChunks] = useState<BookChunkDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [actionLoading, setActionLoading] = useState('');
  const [error, setError] = useState('');
  const [expandedChunk, setExpandedChunk] = useState<string | null>(null);
  const [showChunks, setShowChunks] = useState(false);

  const fetchBook = async () => {
    if (!id) return;
    setLoading(true);
    setError('');
    try {
      const b = await getBookById(id);
      setBook(b);

      if (b.chunkCount > 0) {
        const c = await getBookChunks(id);
        setChunks(c.chunks);
      }
    } catch {
      setError('Failed to load book details.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchBook();
  }, [id]);

  const handleProcess = async () => {
    if (!id) return;
    setActionLoading('process');
    try {
      await processBook(id);
      await fetchBook();
    } catch {
      setError('Processing failed.');
    } finally {
      setActionLoading('');
    }
  };

  const handleEmbed = async () => {
    if (!id) return;
    setActionLoading('embed');
    try {
      await embedBook(id);
      await fetchBook();
    } catch {
      setError('Embedding failed.');
    } finally {
      setActionLoading('');
    }
  };

  const handleDelete = async () => {
    if (!id || !book) return;
    if (!confirm(`Delete "${book.title}"? This cannot be undone.`)) return;
    try {
      await deleteBook(id);
      navigate('/books');
    } catch {
      setError('Failed to delete book.');
    }
  };

  if (loading) return <LoadingSpinner message="Loading book details..." />;
  if (!book) return <ErrorAlert message="Book not found." />;

  const canProcess = book.processingStatus === BookProcessingStatus.Uploaded || book.processingStatus === BookProcessingStatus.Failed;
  const canEmbed =
    book.processingStatus === BookProcessingStatus.Uploaded && book.chunkCount > 0
    || book.processingStatus === BookProcessingStatus.Completed && book.chunkCount > 0
    || (book.chunkCount > 0 && !chunks.every(c => c.isEmbedded));

  return (
    <div className="max-w-4xl mx-auto">
      {/* Back */}
      <Link
        to="/books"
        className="inline-flex items-center gap-1.5 text-sm text-[#8b7355] hover:text-[#3d2b1f] mb-6 no-underline"
      >
        <ArrowLeft className="w-4 h-4" />
        Back to Books
      </Link>

      {error && (
        <div className="mb-6">
          <ErrorAlert message={error} />
        </div>
      )}

      {/* Book card */}
      <div className="bg-white/80 border border-[#d4c4a8]/60 rounded-xl p-6 mb-6">
        <div className="flex items-start justify-between gap-4">
          <div className="flex items-start gap-4">
            <div className="w-16 h-20 bg-[#e8dcc8]/60 rounded-lg flex items-center justify-center shrink-0">
              <FileText className="w-8 h-8 text-[#8b7355]" />
            </div>
            <div>
              <h1 className="text-xl font-bold text-[#2d1f14]">{book.title}</h1>
              <p className="text-sm text-[#8b7355] mt-0.5">by {book.author}</p>
              {book.description && (
                <p className="text-sm text-[#a08b6e] mt-2 max-w-lg">{book.description}</p>
              )}
            </div>
          </div>
          <StatusBadge status={book.processingStatus} />
        </div>

        {/* Meta grid */}
        <div className="grid grid-cols-2 sm:grid-cols-4 gap-4 mt-6 pt-6 border-t border-[#d4c4a8]/60">
          {[
            { label: 'File Type', value: book.fileType.toUpperCase() },
            { label: 'File Size', value: formatFileSize(book.fileSizeBytes) },
            { label: 'Pages', value: book.totalPages.toString() },
            { label: 'Chunks', value: book.chunkCount.toString() },
            { label: 'Genre', value: book.genre ?? '—' },
            { label: 'Language', value: book.language ?? '—' },
            { label: 'Uploaded', value: formatDate(book.uploadedAt) },
            { label: 'Processed', value: formatDate(book.processedAt) },
          ].map(({ label, value }) => (
            <div key={label}>
              <p className="text-xs text-[#a08b6e] uppercase tracking-wide">{label}</p>
              <p className="text-sm text-[#3d2b1f] mt-0.5 font-medium">{value}</p>
            </div>
          ))}
        </div>

        {book.processingError && (
          <div className="mt-4 p-3 bg-red-50 border border-red-200 rounded-lg">
            <p className="text-xs text-red-600 font-medium">Processing Error</p>
            <p className="text-sm text-red-700 mt-1">{book.processingError}</p>
          </div>
        )}

        {/* Actions */}
        <div className="flex items-center gap-3 mt-6 pt-6 border-t border-[#d4c4a8]/60">
          {canProcess && (
            <button
              onClick={handleProcess}
              disabled={!!actionLoading}
              className="flex items-center gap-2 px-4 py-2 bg-amber-100 text-amber-700 hover:bg-amber-200 rounded-lg text-sm font-medium transition-colors cursor-pointer disabled:opacity-50"
            >
              {actionLoading === 'process' ? (
                <Loader2 className="w-4 h-4 animate-spin" />
              ) : (
                <Play className="w-4 h-4" />
              )}
              Process Book
            </button>
          )}
          {canEmbed && (
            <button
              onClick={handleEmbed}
              disabled={!!actionLoading}
              className="flex items-center gap-2 px-4 py-2 bg-[#8b6b4a]/10 text-[#8b6b4a] hover:bg-[#8b6b4a]/20 rounded-lg text-sm font-medium transition-colors cursor-pointer disabled:opacity-50"
            >
              {actionLoading === 'embed' ? (
                <Loader2 className="w-4 h-4 animate-spin" />
              ) : (
                <Zap className="w-4 h-4" />
              )}
              Generate Embeddings
            </button>
          )}
          <Link
            to={`/search?bookId=${book.id}`}
            className="flex items-center gap-2 px-4 py-2 bg-[#e8dcc8]/60 text-[#5c3d2e] hover:bg-[#e0d0b8] rounded-lg text-sm font-medium transition-colors no-underline"
          >
            Search this book
          </Link>
          <div className="flex-1" />
          <button
            onClick={handleDelete}
            className="flex items-center gap-2 px-4 py-2 text-red-500 hover:bg-red-50 rounded-lg text-sm font-medium transition-colors cursor-pointer"
          >
            <Trash2 className="w-4 h-4" />
            Delete
          </button>
        </div>
      </div>

      {/* Chunks */}
      {chunks.length > 0 && (
        <div className="bg-white/80 border border-[#d4c4a8]/60 rounded-xl">
          <button
            onClick={() => setShowChunks(!showChunks)}
            className="w-full flex items-center justify-between px-6 py-4 text-left cursor-pointer"
          >
            <span className="text-sm font-semibold text-[#2d1f14]">
              Text Chunks ({chunks.length})
            </span>
            {showChunks ? (
              <ChevronUp className="w-4 h-4 text-[#8b7355]" />
            ) : (
              <ChevronDown className="w-4 h-4 text-[#8b7355]" />
            )}
          </button>

          {showChunks && (
            <div className="border-t border-[#d4c4a8]/60 divide-y divide-[#d4c4a8]/30 max-h-[60vh] overflow-y-auto">
              {chunks.map((chunk) => (
                <div key={chunk.id} className="px-6 py-3">
                  <button
                    onClick={() =>
                      setExpandedChunk(expandedChunk === chunk.id ? null : chunk.id)
                    }
                    className="w-full flex items-center justify-between text-left cursor-pointer"
                  >
                    <div className="flex items-center gap-3 text-xs text-[#8b7355]">
                      <span className="font-mono">#{chunk.chunkIndex + 1}</span>
                      {chunk.chapterTitle && (
                        <span className="text-[#a08b6e]">{chunk.chapterTitle}</span>
                      )}
                      <span>
                        pp. {chunk.startPage}–{chunk.endPage}
                      </span>
                      <span>{chunk.tokenCount} tokens</span>
                      {chunk.isEmbedded && (
                        <span className="text-green-700 text-[10px] uppercase">embedded</span>
                      )}
                    </div>
                    {expandedChunk === chunk.id ? (
                      <ChevronUp className="w-3 h-3 text-[#a08b6e]" />
                    ) : (
                      <ChevronDown className="w-3 h-3 text-[#a08b6e]" />
                    )}
                  </button>
                  {expandedChunk === chunk.id && (
                    <p className="mt-2 text-sm text-[#5c3d2e] whitespace-pre-wrap leading-relaxed">
                      {chunk.content}
                    </p>
                  )}
                </div>
              ))}
            </div>
          )}
        </div>
      )}
    </div>
  );
}
