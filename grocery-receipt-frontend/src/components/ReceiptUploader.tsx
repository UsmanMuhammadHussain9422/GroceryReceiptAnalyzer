import React, { useState, useCallback } from 'react';
import { Upload, FileText, AlertCircle } from 'lucide-react';
import { useReceipts } from '../hooks/useReceipts';

interface ReceiptUploaderProps {
    onUploadComplete?: () => void;
}

export const ReceiptUploader: React.FC<ReceiptUploaderProps> = ({ onUploadComplete }) => {
    const { uploadReceipts, loading, error } = useReceipts();
    const [dragOver, setDragOver] = useState(false);
    const [uploadProgress, setUploadProgress] = useState<{
        current: number;
        total: number;
        message: string;
    } | null>(null);

    const handleFileSelect = useCallback(async (files: FileList) => {
        if (files.length === 0) return;

        try {
            await uploadReceipts(files, (current, total, message) => {
                setUploadProgress({ current, total, message });
            });

            setUploadProgress(null);
            onUploadComplete?.();
        } catch (err) {
            setUploadProgress(null);
            console.error('Upload failed:', err);
        }
    }, [uploadReceipts, onUploadComplete]);

    const handleDrop = useCallback((e: React.DragEvent<HTMLDivElement>) => {
        e.preventDefault();
        setDragOver(false);

        const files = e.dataTransfer.files;
        if (files.length > 0) {
            handleFileSelect(files);
        }
    }, [handleFileSelect]);

    const handleDragOver = useCallback((e: React.DragEvent<HTMLDivElement>) => {
        e.preventDefault();
        setDragOver(true);
    }, []);

    const handleDragLeave = useCallback((e: React.DragEvent<HTMLDivElement>) => {
        e.preventDefault();
        setDragOver(false);
    }, []);

    return (
        <div className="max-w-4xl mx-auto p-6">
            <div className="bg-white rounded-lg shadow-lg p-8">
                <div className="text-center mb-8">
                    <Upload className="w-16 h-16 text-blue-500 mx-auto mb-4" />
                    <h2 className="text-2xl font-bold text-gray-800 mb-2">Upload Grocery Receipts</h2>
                    <p className="text-gray-600">Upload images of your receipts for automatic processing</p>
                </div>

                {error && (
                    <div className="mb-6 p-4 bg-red-50 border border-red-200 rounded-lg flex items-center">
                        <AlertCircle className="w-5 h-5 text-red-500 mr-2" />
                        <span className="text-red-700">{error}</span>
                    </div>
                )}

                <div
                    className={`border-2 border-dashed rounded-lg p-8 text-center transition-colors ${dragOver
                            ? 'border-blue-400 bg-blue-50'
                            : 'border-gray-300 hover:border-blue-400'
                        }`}
                    onDrop={handleDrop}
                    onDragOver={handleDragOver}
                    onDragLeave={handleDragLeave}
                >
                    <input
                        type="file"
                        multiple
                        accept="image/*"
                        onChange={(e) => e.target.files && handleFileSelect(e.target.files)}
                        className="hidden"
                        id="receipt-upload"
                        disabled={loading}
                    />

                    {loading ? (
                        <div>
                            <div className="inline-block animate-spin rounded-full h-12 w-12 border-b-2 border-blue-500 mb-4"></div>
                            {uploadProgress && (
                                <div>
                                    <p className="text-gray-600 mb-2">{uploadProgress.message}</p>
                                    <div className="w-full bg-gray-200 rounded-full h-2">
                                        <div
                                            className="bg-blue-600 h-2 rounded-full transition-all duration-300"
                                            style={{ width: `${(uploadProgress.current / uploadProgress.total) * 100}%` }}
                                        ></div>
                                    </div>
                                    <p className="text-sm text-gray-500 mt-2">
                                        {uploadProgress.current} of {uploadProgress.total} files processed
                                    </p>
                                </div>
                            )}
                        </div>
                    ) : (
                        <label htmlFor="receipt-upload" className="cursor-pointer">
                            <FileText className="w-12 h-12 text-gray-400 mx-auto mb-4" />
                            <p className="text-lg text-gray-600 mb-2">
                                {dragOver ? 'Drop files here' : 'Click to upload or drag and drop'}
                            </p>
                            <p className="text-sm text-gray-400">PNG, JPG, JPEG up to 50MB each</p>
                        </label>
                    )}
                </div>
            </div>
        </div>
    );
};