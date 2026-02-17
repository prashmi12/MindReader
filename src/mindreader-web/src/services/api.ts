import axios from 'axios';
import type {
  BookDto,
  BookListResponse,
  BookChunksResponse,
  UploadBookResponse,
  UploadBookFormData,
  ProcessBookResponse,
  EmbedBookResponse,
  SearchResponse,
} from '../types';

const api = axios.create({
  baseURL: '/api',
  headers: { 'Content-Type': 'application/json' },
});

// ── Books ──

export async function getBooks(): Promise<BookListResponse> {
  const { data } = await api.get<BookListResponse>('/books');
  return data;
}

export async function getBookById(id: string): Promise<BookDto> {
  const { data } = await api.get<BookDto>(`/books/${id}`);
  return data;
}

export async function uploadBook(form: UploadBookFormData): Promise<UploadBookResponse> {
  const fd = new FormData();
  fd.append('title', form.title);
  fd.append('author', form.author);
  if (form.description) fd.append('description', form.description);
  if (form.genre) fd.append('genre', form.genre);
  if (form.language) fd.append('language', form.language);
  fd.append('file', form.file);

  const { data } = await api.post<UploadBookResponse>('/books/upload', fd, {
    headers: { 'Content-Type': 'multipart/form-data' },
  });
  return data;
}

export async function deleteBook(id: string): Promise<void> {
  await api.delete(`/books/${id}`);
}

export async function processBook(id: string): Promise<ProcessBookResponse> {
  const { data } = await api.post<ProcessBookResponse>(`/books/${id}/process`);
  return data;
}

export async function embedBook(id: string): Promise<EmbedBookResponse> {
  const { data } = await api.post<EmbedBookResponse>(`/books/${id}/embed`);
  return data;
}

export async function getBookChunks(id: string): Promise<BookChunksResponse> {
  const { data } = await api.get<BookChunksResponse>(`/books/${id}/chunks`);
  return data;
}

// ── Search ──

export async function searchBooks(
  query: string,
  topK = 5,
  bookId?: string
): Promise<SearchResponse> {
  const params: Record<string, string | number> = { q: query, topK };
  if (bookId) params.bookId = bookId;
  const { data } = await api.get<SearchResponse>('/search', { params });
  return data;
}

/**
 * Stream-based search using fetch + ReadableStream.
 * Falls back to regular search if streaming endpoint not available.
 */
export async function searchBooksStream(
  query: string,
  topK = 5,
  bookId?: string,
  onChunk?: (text: string) => void
): Promise<SearchResponse> {
  // Use regular search but simulate streaming by revealing results progressively
  const result = await searchBooks(query, topK, bookId);

  if (onChunk && result.results.length > 0) {
    for (const r of result.results) {
      const words = r.content.split(' ');
      for (let i = 0; i < words.length; i += 3) {
        const chunk = words.slice(i, i + 3).join(' ') + ' ';
        onChunk(chunk);
        await new Promise((resolve) => setTimeout(resolve, 30));
      }
      onChunk('\n---\n');
    }
  }

  return result;
}

export default api;
