import { useState, useRef, useEffect } from 'react';
import { useSearchParams, Link } from 'react-router-dom';
import { Search, Loader2, BookOpen, Clock, Sparkles } from 'lucide-react';
import { searchBooksStream, getBooks } from '../services/api';
import type { SearchResultDto, BookDto } from '../types';
import ErrorAlert from '../components/ErrorAlert';

export default function SearchPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const initialQuery = searchParams.get('q') ?? '';
  const initialBookId = searchParams.get('bookId') ?? '';

  const [query, setQuery] = useState(initialQuery);
  const [topK, setTopK] = useState(5);
  const [bookId, setBookId] = useState(initialBookId);
  const [books, setBooks] = useState<BookDto[]>([]);

  const [results, setResults] = useState<SearchResultDto[]>([]);
  const [streamingText, setStreamingText] = useState('');
  const [isStreaming, setIsStreaming] = useState(false);
  const [searchTime, setSearchTime] = useState<number | null>(null);
  const [totalResults, setTotalResults] = useState(0);
  const [error, setError] = useState('');
  const [hasSearched, setHasSearched] = useState(false);

  const streamRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    getBooks()
      .then((res) => setBooks(res.books))
      .catch(() => {});
  }, []);

  // Auto-search if query params present
  useEffect(() => {
    if (initialQuery) {
      handleSearch();
    }
  }, []);

  const handleSearch = async (e?: React.FormEvent) => {
    e?.preventDefault();
    if (!query.trim()) return;

    setSearchParams({ q: query, ...(bookId ? { bookId } : {}) });
    setIsStreaming(true);
    setStreamingText('');
    setResults([]);
    setError('');
    setHasSearched(true);
    setSearchTime(null);
    setTotalResults(0);

    try {
      const res = await searchBooksStream(
        query,
        topK,
        bookId || undefined,
        (chunk) => {
          setStreamingText((prev) => prev + chunk);
          // Auto-scroll streaming area
          if (streamRef.current) {
            streamRef.current.scrollTop = streamRef.current.scrollHeight;
          }
        }
      );

      setResults(res.results);
      setSearchTime(res.searchTimeMs);
      setTotalResults(res.totalResults);
    } catch {
      setError('Search failed. Make sure the API is running and books are embedded.');
    } finally {
      setIsStreaming(false);
    }
  };

  return (
    <div className="max-w-4xl mx-auto">
      <div className="mb-8">
        <h1 className="text-2xl font-bold text-[#2d1f14] flex items-center gap-2">
          <Sparkles className="w-6 h-6 text-[#8b6b4a]" />
          Semantic Search
        </h1>
        <p className="text-sm text-[#8b7355] mt-1">
          Search across your books using natural language. Results are ranked by semantic similarity.
        </p>
      </div>

      {/* Search form */}
      <form onSubmit={handleSearch} style={{ marginBottom: 32 }}>
        <div style={{ display: 'flex', gap: 12, alignItems: 'stretch', marginBottom: 16 }}>
          <div style={{ flex: 1, position: 'relative', display: 'flex', alignItems: 'center' }}>
            <Search style={{ position: 'absolute', left: 14, width: 20, height: 20, color: '#b8a58e', pointerEvents: 'none' }} />
            <input
              type="text"
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              placeholder="Ask anything about your books…"
              style={{ width: '100%', paddingLeft: 44, paddingRight: 16, paddingTop: 14, paddingBottom: 14, fontSize: 14, borderRadius: 12, border: '1px solid #c4b090', background: '#faf6f0', color: '#2d1f14', outline: 'none' }}
            />
          </div>
          <button
            type="submit"
            disabled={isStreaming || !query.trim()}
            style={{ padding: '14px 32px', fontSize: 15, fontWeight: 600, borderRadius: 12, border: 'none', background: isStreaming || !query.trim() ? '#d4c4a8' : '#8b6b4a', color: isStreaming || !query.trim() ? '#a08b6e' : 'white', cursor: isStreaming || !query.trim() ? 'not-allowed' : 'pointer', whiteSpace: 'nowrap' }}
          >
            {isStreaming ? <Loader2 className="w-5 h-5 animate-spin" /> : 'Search'}
          </button>
        </div>

        {/* Filters */}
        <div className="flex items-center gap-4" style={{ marginTop: 16 }}>
          <div className="flex items-center gap-2">
            <label className="text-xs text-[#a08b6e]">Top K:</label>
            <select
              value={topK}
              onChange={(e) => setTopK(Number(e.target.value))}
              className="bg-[#faf6f0] border border-[#c4b090] text-sm text-[#5c3d2e] rounded-lg px-2 py-1 focus:outline-none focus:ring-1 focus:ring-[#8b6b4a]"
            >
              {[3, 5, 10, 15, 20].map((v) => (
                <option key={v} value={v}>
                  {v}
                </option>
              ))}
            </select>
          </div>

          {books.length > 0 && (
            <div className="flex items-center gap-2">
              <label className="text-xs text-[#a08b6e]">Book:</label>
              <select
                value={bookId}
                onChange={(e) => setBookId(e.target.value)}
                className="bg-[#faf6f0] border border-[#c4b090] text-sm text-[#5c3d2e] rounded-lg px-2 py-1 focus:outline-none focus:ring-1 focus:ring-[#8b6b4a] max-w-48"
              >
                <option value="">All books</option>
                {books.map((b) => (
                  <option key={b.id} value={b.id}>
                    {b.title}
                  </option>
                ))}
              </select>
            </div>
          )}
        </div>
      </form>

      {error && <ErrorAlert message={error} />}

      {/* Streaming output */}
      {(isStreaming || streamingText) && (
        <div className="mb-6 bg-white/80 border border-[#d4c4a8]/60 rounded-xl overflow-hidden">
          <div className="px-4 py-3 border-b border-[#d4c4a8]/60 flex items-center gap-2">
            {isStreaming && <Loader2 className="w-4 h-4 text-[#8b6b4a] animate-spin" />}
            <span className="text-xs font-medium text-[#8b7355] uppercase tracking-wide">
              {isStreaming ? 'Streaming results…' : 'Streaming complete'}
            </span>
          </div>
          <div
            ref={streamRef}
            className="p-4 max-h-64 overflow-y-auto font-mono text-sm text-[#5c3d2e] whitespace-pre-wrap leading-relaxed"
          >
            <span className={isStreaming ? 'streaming-cursor' : ''}>{streamingText}</span>
          </div>
        </div>
      )}

      {/* Search stats */}
      {searchTime !== null && !isStreaming && (
        <div className="flex items-center gap-4 mb-4 text-xs text-[#a08b6e]">
          <span className="flex items-center gap-1">
            <Clock className="w-3.5 h-3.5" />
            {searchTime.toFixed(1)} ms
          </span>
          <span>
            {totalResults} result{totalResults !== 1 ? 's' : ''}
          </span>
        </div>
      )}

      {/* Result cards */}
      {!isStreaming && results.length > 0 && (
        <div className="space-y-4">
          {results.map((r, i) => (
            <div
              key={r.chunkId}
              className="bg-white/80 border border-[#d4c4a8]/60 rounded-xl p-5 hover:border-[#b8a080]/80 transition-colors"
            >
              <div className="flex items-start justify-between gap-3 mb-3">
                <div className="flex items-center gap-3">
                  <span className="text-xs font-mono text-[#8b6b4a] bg-[#8b6b4a]/10 px-2 py-0.5 rounded">
                    #{i + 1}
                  </span>
                  <Link
                    to={`/books/${r.bookId}`}
                    className="flex items-center gap-1.5 text-sm font-medium text-[#2d1f14] hover:text-[#8b6b4a] no-underline"
                  >
                    <BookOpen className="w-3.5 h-3.5" />
                    {r.bookTitle}
                  </Link>
                  <span className="text-xs text-[#a08b6e]">by {r.bookAuthor}</span>
                </div>
                <div className="flex items-center gap-2 shrink-0">
                  <span className="text-xs text-[#a08b6e]">
                    pp. {r.startPage}–{r.endPage}
                  </span>
                  <span className="text-xs font-mono text-green-700 bg-green-100 px-2 py-0.5 rounded">
                    {(r.score * 100).toFixed(1)}%
                  </span>
                </div>
              </div>
              {r.chapterTitle && (
                <p className="text-xs text-[#8b6b4a]/70 mb-2">{r.chapterTitle}</p>
              )}
              <p className="text-sm text-[#5c3d2e] leading-relaxed whitespace-pre-wrap">
                {r.content}
              </p>
            </div>
          ))}
        </div>
      )}

      {/* Empty state */}
      {hasSearched && !isStreaming && results.length === 0 && !error && (
        <div className="text-center py-16">
          <Search className="w-10 h-10 text-[#c4b090] mx-auto mb-3" />
          <p className="text-sm text-[#8b7355]">No results found for "{query}"</p>
          <p className="text-xs text-[#a08b6e] mt-1">
            Try a different query or make sure your books are processed and embedded.
          </p>
        </div>
      )}
    </div>
  );
}
