import React from 'react';
import { Upload, FileText, RefreshCw } from 'lucide-react';

interface UploadAreaProps {
    onFileUpload: (files: File[]) => void;
    isProcessing: boolean;
    receiptsCount: number;
    onRefreshData: () => void;
    loading: boolean;
    onNavigateToDashboard: () => void;
}

export const UploadArea: React.FC<UploadAreaProps> = ({
    onFileUpload,
    isProcessing,
    receiptsCount,
    onRefreshData,
    loading,
    onNavigateToDashboard
}) => (
    <div className="max-w-4xl mx-auto p-6">
        <div className="bg-white rounded-lg shadow-lg p-8">
            <div className="text-center mb-8">
                <Upload className="w-16 h-16 text-blue-500 mx-auto mb-4" />
                <h2 className="text-2xl font-bold text-gray-800 mb-2">Upload Grocery Receipts</h2>
                <p className="text-gray-600">Upload images of your receipts for automatic OCR processing</p>
            </div>

            <div className="border-2 border-dashed border-gray-300 rounded-lg p-8 text-center hover:border-blue-400 transition-colors">
                <input
                    type="file"
                    multiple
                    accept="image/*"
                    onChange={(e) => onFileUpload(Array.from(e.target.files || []))}
                    className="hidden"
                    id="receipt-upload"
                    disabled={isProcessing}
                />
                <label htmlFor="receipt-upload" className={`cursor-pointer ${isProcessing ? 'opacity-50' : ''}`}>
                    <FileText className="w-12 h-12 text-gray-400 mx-auto mb-4" />
                    <p className="text-lg text-gray-600 mb-2">
                        {isProcessing ? 'Processing...' : 'Click to upload receipt images'}
                    </p>
                    <p className="text-sm text-gray-400">PNG, JPG, JPEG up to 50MB each</p>
                </label>
            </div>

            {isProcessing && (
                <div className="mt-6 text-center">
                    <div className="inline-block animate-spin rounded-full h-8 w-8 border-b-2 border-blue-500"></div>
                    <p className="mt-2 text-gray-600">Processing receipts with OCR...</p>
                    <p className="mt-1 text-sm text-gray-500">This may take a few moments per receipt</p>
                </div>
            )}

            {receiptsCount > 0 && (
                <div className="mt-6 text-center">
                    <p className="text-gray-600 mb-4">You have {receiptsCount} receipts uploaded</p>
                    <button
                        onClick={onNavigateToDashboard}
                        className="bg-blue-500 text-white px-6 py-3 rounded-lg hover:bg-blue-600 transition-colors mr-4"
                    >
                        View Dashboard
                    </button>
                    <button
                        onClick={onRefreshData}
                        className="bg-gray-500 text-white px-6 py-3 rounded-lg hover:bg-gray-600 transition-colors"
                        disabled={loading}
                    >
                        <RefreshCw className={`w-4 h-4 inline mr-2 ${loading ? 'animate-spin' : ''}`} />
                        Refresh Data
                    </button>
                </div>
            )}
        </div>
    </div>
);