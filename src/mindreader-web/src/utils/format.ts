import { BookProcessingStatus } from '../types';

export function formatFileSize(bytes: number): string {
  if (bytes === 0) return '0 B';
  const k = 1024;
  const sizes = ['B', 'KB', 'MB', 'GB'];
  const i = Math.floor(Math.log(bytes) / Math.log(k));
  return parseFloat((bytes / Math.pow(k, i)).toFixed(1)) + ' ' + sizes[i];
}

export function formatDate(dateStr?: string): string {
  if (!dateStr) return '—';
  return new Date(dateStr).toLocaleDateString('en-US', {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  });
}

export function statusColor(status: BookProcessingStatus): string {
  switch (status) {
    case BookProcessingStatus.Completed:
      return 'text-green-700 bg-green-100';
    case BookProcessingStatus.Failed:
      return 'text-red-700 bg-red-100';
    case BookProcessingStatus.Uploaded:
      return 'text-stone-600 bg-stone-100';
    default:
      return 'text-amber-700 bg-amber-100';
  }
}

export function statusLabel(status: BookProcessingStatus): string {
  const labels: Record<number, string> = {
    [BookProcessingStatus.Uploaded]: 'Uploaded',
    [BookProcessingStatus.Extracting]: 'Extracting',
    [BookProcessingStatus.Chunking]: 'Chunking',
    [BookProcessingStatus.Embedding]: 'Embedding',
    [BookProcessingStatus.Indexing]: 'Indexing',
    [BookProcessingStatus.Completed]: 'Completed',
    [BookProcessingStatus.Failed]: 'Failed',
  };
  return labels[status] ?? 'Unknown';
}
