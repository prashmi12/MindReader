import { Loader2 } from 'lucide-react';

interface Props {
  message?: string;
}

export default function LoadingSpinner({ message = 'Loading...' }: Props) {
  return (
    <div className="flex flex-col items-center justify-center py-20 gap-3">
      <Loader2 className="w-8 h-8 text-[#8b6b4a] animate-spin" />
      <p className="text-sm text-[#8b7355]">{message}</p>
    </div>
  );
}
