// ── Book ──
export interface BookDto {
  id: string;
  title: string;
  author: string;
  description?: string;
  coverImageUrl?: string;
  genre?: string;
  language?: string;
  totalPages: number;
  fileSizeBytes: number;
  originalFileName: string;
  fileType: string;
  filePath: string;
  processingStatus: BookProcessingStatus;
  status: string;
  processingError?: string;
  processedAt?: string;
  uploadedAt?: string;
  createdAt: string;
  chunkCount: number;
}

export enum BookProcessingStatus {
  Uploaded = 0,
  Extracting = 1,
  Chunking = 2,
  Embedding = 3,
  Indexing = 4,
  Completed = 5,
  Failed = 6,
}

export interface BookListResponse {
  books: BookDto[];
  totalCount: number;
}

export interface UploadBookResponse {
  id: string;
  status: string;
  message: string;
}

// ── Chunks ──
export interface BookChunkDto {
  id: string;
  bookId: string;
  chunkIndex: number;
  content: string;
  startPage: number;
  endPage: number;
  tokenCount: number;
  chapterTitle?: string;
  isEmbedded: boolean;
}

export interface BookChunksResponse {
  bookId: string;
  chunks: BookChunkDto[];
  totalChunks: number;
  totalTokens: number;
}

// ── Search ──
export interface SearchResultDto {
  chunkId: string;
  bookId: string;
  bookTitle: string;
  bookAuthor: string;
  content: string;
  score: number;
  startPage: number;
  endPage: number;
  chapterTitle?: string;
}

export interface SearchResponse {
  query: string;
  totalResults: number;
  searchTimeMs: number;
  results: SearchResultDto[];
}

// ── Process / Embed responses ──
export interface ProcessBookResponse {
  bookId: string;
  chunksCreated: number;
  totalTokens: number;
  message: string;
}

export interface EmbedBookResponse {
  bookId: string;
  embeddedChunks: number;
  message: string;
}

// ── Upload form ──
export interface UploadBookFormData {
  title: string;
  author: string;
  description?: string;
  genre?: string;
  language?: string;
  file: File;
}
