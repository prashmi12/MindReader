import { BookProcessingStatus } from '../types';
import { statusColor, statusLabel } from '../utils/format';

interface Props {
  status: BookProcessingStatus;
}

export default function StatusBadge({ status }: Props) {
  return (
    <span
      className={`inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-medium ${statusColor(status)}`}
    >
      <span
        className={`w-1.5 h-1.5 rounded-full ${
          status === BookProcessingStatus.Completed
            ? 'bg-green-500'
            : status === BookProcessingStatus.Failed
            ? 'bg-red-500'
            : status === BookProcessingStatus.Uploaded
            ? 'bg-stone-400'
            : 'bg-amber-500 animate-pulse'
        }`}
      />
      {statusLabel(status)}
    </span>
  );
}
