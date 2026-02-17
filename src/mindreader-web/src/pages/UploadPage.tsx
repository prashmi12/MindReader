import { useState, useRef } from 'react';
import { useNavigate } from 'react-router-dom';
import { Upload, FileUp, X, Loader2 } from 'lucide-react';
import { uploadBook } from '../services/api';
import ErrorAlert from '../components/ErrorAlert';

export default function UploadPage() {
  const navigate = useNavigate();
  const fileInputRef = useRef<HTMLInputElement>(null);

  const [title, setTitle] = useState('');
  const [author, setAuthor] = useState('');
  const [description, setDescription] = useState('');
  const [genre, setGenre] = useState('');
  const [language, setLanguage] = useState('en');
  const [file, setFile] = useState<File | null>(null);
  const [dragActive, setDragActive] = useState(false);
  const [uploading, setUploading] = useState(false);
  const [error, setError] = useState('');

  const handleDrag = (e: React.DragEvent) => {
    e.preventDefault();
    e.stopPropagation();
    setDragActive(e.type === 'dragenter' || e.type === 'dragover');
  };

  const handleDrop = (e: React.DragEvent) => {
    e.preventDefault();
    setDragActive(false);
    const dropped = e.dataTransfer.files[0];
    if (dropped && (dropped.name.endsWith('.pdf') || dropped.name.endsWith('.epub'))) {
      setFile(dropped);
      if (!title) setTitle(dropped.name.replace(/\.(pdf|epub)$/i, ''));
    }
  };

  const handleFileChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const selected = e.target.files?.[0] ?? null;
    if (selected) {
      setFile(selected);
      if (!title) setTitle(selected.name.replace(/\.(pdf|epub)$/i, ''));
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!file || !title || !author) return;

    setUploading(true);
    setError('');

    try {
      const res = await uploadBook({
        title,
        author,
        description: description || undefined,
        genre: genre || undefined,
        language: language || undefined,
        file,
      });
      navigate(`/books/${res.id}`);
    } catch (err: unknown) {
      const msg =
        (err as { response?: { data?: { error?: string } } })?.response?.data?.error ??
        'Upload failed. Please try again.';
      setError(msg);
    } finally {
      setUploading(false);
    }
  };

  return (
    <div className="max-w-2xl mx-auto">
      <div style={{ marginBottom: 32 }}>
        <h1 className="text-2xl font-bold text-[#2d1f14]">Upload Book</h1>
        <p className="text-sm text-[#8b7355] mt-1">
          Upload a PDF or EPUB file to add it to your library.
        </p>
      </div>

      {error && (
        <div className="mb-6">
          <ErrorAlert message={error} />
        </div>
      )}

      <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: 24 }}>
        {/* Drop zone */}
        <div
          onDragEnter={handleDrag}
          onDragLeave={handleDrag}
          onDragOver={handleDrag}
          onDrop={handleDrop}
          onClick={() => fileInputRef.current?.click()}
          className={`border-2 border-dashed rounded-xl p-8 text-center cursor-pointer transition-colors ${
            dragActive
              ? 'border-[#8b6b4a] bg-[#8b6b4a]/5'
              : file
              ? 'border-green-500/50 bg-green-50'
              : 'border-[#c4b090] hover:border-[#a08b6e] bg-white/60'
          }`}
        >
          <input
            ref={fileInputRef}
            type="file"
            accept=".pdf,.epub"
            onChange={handleFileChange}
            className="hidden"
          />
          {file ? (
            <div className="flex items-center justify-center gap-3">
              <FileUp className="w-6 h-6 text-green-600" />
              <span className="text-green-700 font-medium">{file.name}</span>
              <button
                type="button"
                onClick={(e) => {
                  e.stopPropagation();
                  setFile(null);
                }}
                className="p-1 hover:bg-[#e8dcc8] rounded cursor-pointer"
              >
                <X className="w-4 h-4 text-[#8b7355]" />
              </button>
            </div>
          ) : (
            <>
              <Upload className="w-10 h-10 text-[#b8a58e] mx-auto mb-3" />
              <p className="text-sm text-[#5c3d2e] font-medium">
                Drop your file here, or click to browse
              </p>
              <p className="text-xs text-[#a08b6e] mt-1">PDF or EPUB — up to 20 MB</p>
            </>
          )}
        </div>

        {/* Fields */}
        <div className="grid grid-cols-2" style={{ gap: 16 }}>
          <div className="col-span-2 sm:col-span-1">
            <label className="block text-sm font-medium text-[#5c3d2e] mb-1.5">
              Title <span className="text-red-500">*</span>
            </label>
            <input
              type="text"
              value={title}
              onChange={(e) => setTitle(e.target.value)}
              required
              className="w-full px-3 py-2 bg-[#faf6f0] border border-[#c4b090] rounded-lg text-sm text-[#2d1f14] placeholder-[#b8a58e] focus:outline-none focus:ring-2 focus:ring-[#8b6b4a] focus:border-transparent"
              placeholder="Book title"
            />
          </div>
          <div className="col-span-2 sm:col-span-1">
            <label className="block text-sm font-medium text-[#5c3d2e] mb-1.5">
              Author <span className="text-red-500">*</span>
            </label>
            <input
              type="text"
              value={author}
              onChange={(e) => setAuthor(e.target.value)}
              required
              className="w-full px-3 py-2 bg-[#faf6f0] border border-[#c4b090] rounded-lg text-sm text-[#2d1f14] placeholder-[#b8a58e] focus:outline-none focus:ring-2 focus:ring-[#8b6b4a] focus:border-transparent"
              placeholder="Author name"
            />
          </div>
        </div>

        <div>
          <label className="block text-sm font-medium text-[#5c3d2e] mb-1.5">Description</label>
          <textarea
            value={description}
            onChange={(e) => setDescription(e.target.value)}
            rows={3}
            className="w-full px-3 py-2 bg-[#faf6f0] border border-[#c4b090] rounded-lg text-sm text-[#2d1f14] placeholder-[#b8a58e] focus:outline-none focus:ring-2 focus:ring-[#8b6b4a] focus:border-transparent resize-none"
            placeholder="Brief description of the book"
          />
        </div>

        <div className="grid grid-cols-2" style={{ gap: 16 }}>
          <div>
            <label className="block text-sm font-medium text-[#5c3d2e] mb-1.5">Genre</label>
            <input
              type="text"
              value={genre}
              onChange={(e) => setGenre(e.target.value)}
              className="w-full px-3 py-2 bg-[#faf6f0] border border-[#c4b090] rounded-lg text-sm text-[#2d1f14] placeholder-[#b8a58e] focus:outline-none focus:ring-2 focus:ring-[#8b6b4a] focus:border-transparent"
              placeholder="e.g. Science Fiction"
            />
          </div>
          <div>
            <label className="block text-sm font-medium text-[#5c3d2e] mb-1.5">Language</label>
            <input
              type="text"
              value={language}
              onChange={(e) => setLanguage(e.target.value)}
              className="w-full px-3 py-2 bg-[#faf6f0] border border-[#c4b090] rounded-lg text-sm text-[#2d1f14] placeholder-[#b8a58e] focus:outline-none focus:ring-2 focus:ring-[#8b6b4a] focus:border-transparent"
              placeholder="en"
            />
          </div>
        </div>

        <button
          type="submit"
          disabled={uploading || !file || !title || !author}
          className="w-full flex items-center justify-center gap-2 px-4 py-3 bg-[#8b6b4a] hover:bg-[#725639] disabled:bg-[#d4c4a8] disabled:text-[#a08b6e] text-white font-medium rounded-lg transition-colors cursor-pointer disabled:cursor-not-allowed"
        >
          {uploading ? (
            <>
              <Loader2 className="w-4 h-4 animate-spin" />
              Uploading…
            </>
          ) : (
            <>
              <Upload className="w-4 h-4" />
              Upload Book
            </>
          )}
        </button>
      </form>
    </div>
  );
}
