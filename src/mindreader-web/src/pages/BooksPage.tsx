import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { BookOpen, Trash2, FileText } from 'lucide-react';
import { getBooks, deleteBook } from '../services/api';
import type { BookDto } from '../types';
import StatusBadge from '../components/StatusBadge';
import LoadingSpinner from '../components/LoadingSpinner';
import ErrorAlert from '../components/ErrorAlert';
import { formatFileSize, formatDate } from '../utils/format';

export default function BooksPage() {
  const [books, setBooks] = useState<BookDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const fetchBooks = async () => {
    setLoading(true);
    setError('');
    try {
      const res = await getBooks();
      setBooks(res.books);
    } catch {
      setError('Failed to load books. Make sure the API server is running.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchBooks();
  }, []);

  const handleDelete = async (id: string, title: string) => {
    if (!confirm(`Delete "${title}"? This cannot be undone.`)) return;
    try {
      await deleteBook(id);
      setBooks((prev) => prev.filter((b) => b.id !== id));
    } catch {
      setError('Failed to delete book.');
    }
  };

  if (loading) return <LoadingSpinner message="Loading books..." />;

  return (
    <div>
      {/* Header */}
      <div className="flex items-center justify-between mb-8">
        <div>
          <h1 className="text-2xl font-bold text-[#2d1f14]">Books</h1>
          <p className="text-sm text-[#8b7355] mt-1">
            {books.length} book{books.length !== 1 ? 's' : ''} in your library
          </p>
        </div>
        <Link
          to="/upload"
          className="px-4 py-2 bg-[#8b6b4a] hover:bg-[#725639] text-white text-sm font-medium rounded-lg transition-colors no-underline"
        >
          + Upload Book
        </Link>
      </div>

      {error && <ErrorAlert message={error} onRetry={fetchBooks} />}

      {books.length === 0 && !error ? (
        <div className="text-center py-20">
          <BookOpen className="w-12 h-12 text-[#c4b090] mx-auto mb-4" />
          <h3 className="text-lg text-[#5c3d2e] font-medium">No books yet</h3>
          <p className="text-sm text-[#a08b6e] mt-1">Upload a PDF or EPUB to get started.</p>
          <Link
            to="/upload"
            className="inline-block mt-4 px-4 py-2 bg-[#8b6b4a] hover:bg-[#725639] text-white text-sm rounded-lg no-underline"
          >
            Upload your first book
          </Link>
        </div>
      ) : (
        <div className="grid gap-4">
          {books.map((book) => (
            <div
              key={book.id}
              className="bg-white/80 border border-[#d4c4a8]/60 rounded-xl p-5 hover:border-[#b8a080]/80 transition-colors"
            >
              <div className="flex items-start justify-between gap-4">
                {/* Info */}
                <div className="flex items-start gap-4 min-w-0 flex-1">
                  <div className="w-12 h-14 bg-[#e8dcc8]/60 rounded-lg flex items-center justify-center shrink-0">
                    <FileText className="w-6 h-6 text-[#8b7355]" />
                  </div>
                  <div className="min-w-0">
                    <Link
                      to={`/books/${book.id}`}
                      className="text-[#2d1f14] font-semibold hover:text-[#8b6b4a] transition-colors no-underline"
                    >
                      {book.title}
                    </Link>
                    <p className="text-sm text-[#8b7355] mt-0.5">by {book.author}</p>
                    <div className="flex flex-wrap items-center gap-3 mt-2 text-xs text-[#a08b6e]">
                      <span>{book.fileType.toUpperCase()}</span>
                      <span>•</span>
                      <span>{formatFileSize(book.fileSizeBytes)}</span>
                      <span>•</span>
                      <span>{book.totalPages} pages</span>
                      <span>•</span>
                      <span>{book.chunkCount} chunks</span>
                      {book.genre && (
                        <>
                          <span>•</span>
                          <span className="text-[#8b6b4a]">{book.genre}</span>
                        </>
                      )}
                    </div>
                    <p className="text-xs text-[#b8a58e] mt-1">
                      Uploaded {formatDate(book.uploadedAt)}
                    </p>
                  </div>
                </div>

                {/* Actions */}
                <div className="flex items-center gap-3 shrink-0">
                  <StatusBadge status={book.processingStatus} />
                  <button
                    onClick={() => handleDelete(book.id, book.title)}
                    className="p-2 text-[#a08b6e] hover:text-red-500 hover:bg-red-50 rounded-lg transition-colors cursor-pointer"
                    title="Delete book"
                  >
                    <Trash2 className="w-4 h-4" />
                  </button>
                </div>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
