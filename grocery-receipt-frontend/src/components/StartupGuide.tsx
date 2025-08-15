import React from 'react';
import { Server, Play, Upload, BarChart3, AlertTriangle } from 'lucide-react';

interface StartupGuideProps {
    onGetStarted: () => void;
}

export const StartupGuide: React.FC<StartupGuideProps> = ({ onGetStarted }) => {
    return (
        <div className="max-w-4xl mx-auto p-6">
            <div className="bg-white rounded-lg shadow-lg p-8">
                <div className="text-center mb-8">
                    <div className="text-6xl mb-4">📊</div>
                    <h1 className="text-3xl font-bold text-gray-800 mb-2">
                        Welcome to Grocery Receipt Analyzer
                    </h1>
                    <p className="text-lg text-gray-600">
                        Automatically analyze your grocery receipts and track spending patterns
                    </p>
                </div>

                <div className="grid grid-cols-1 md:grid-cols-2 gap-6 mb-8">
                    <div className="border border-gray-200 rounded-lg p-6">
                        <div className="flex items-center mb-4">
                            <Server className="w-8 h-8 text-blue-500 mr-3" />
                            <h3 className="text-lg font-semibold text-gray-800">Backend Setup</h3>
                        </div>
                        <div className="space-y-2 text-sm text-gray-600">
                            <p>1. Open terminal in the backend folder</p>
                            <p>2. Run: <code className="bg-gray-100 px-1 rounded">dotnet run</code></p>
                            <p>3. Backend will start on https://localhost:7139</p>
                        </div>
                    </div>

                    <div className="border border-gray-200 rounded-lg p-6">
                        <div className="flex items-center mb-4">
                            <Play className="w-8 h-8 text-green-500 mr-3" />
                            <h3 className="text-lg font-semibold text-gray-800">Frontend Setup</h3>
                        </div>
                        <div className="space-y-2 text-sm text-gray-600">
                            <p>1. Open terminal in frontend folder</p>
                            <p>2. Run: <code className="bg-gray-100 px-1 rounded">npm run dev</code></p>
                            <p>3. Frontend will start on http://localhost:3000</p>
                        </div>
                    </div>
                </div>

                <div className="mb-8">
                    <h3 className="text-xl font-semibold text-gray-800 mb-4 text-center">
                        How It Works
                    </h3>
                    <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
                        <div className="text-center">
                            <div className="bg-blue-100 rounded-full w-16 h-16 flex items-center justify-center mx-auto mb-3">
                                <Upload className="w-8 h-8 text-blue-600" />
                            </div>
                            <h4 className="font-semibold text-gray-800 mb-2">1. Upload Receipts</h4>
                            <p className="text-sm text-gray-600">
                                Take photos or upload images of your grocery receipts
                            </p>
                        </div>

                        <div className="text-center">
                            <div className="bg-green-100 rounded-full w-16 h-16 flex items-center justify-center mx-auto mb-3">
                                <BarChart3 className="w-8 h-8 text-green-600" />
                            </div>
                            <h4 className="font-semibold text-gray-800 mb-2">2. AI Processing</h4>
                            <p className="text-sm text-gray-600">
                                OCR technology extracts items, prices, and store information
                            </p>
                        </div>

                        <div className="text-center">
                            <div className="bg-purple-100 rounded-full w-16 h-16 flex items-center justify-center mx-auto mb-3">
                                <AlertTriangle className="w-8 h-8 text-purple-600" />
                            </div>
                            <h4 className="font-semibold text-gray-800 mb-2">3. Get Insights</h4>
                            <p className="text-sm text-gray-600">
                                View analytics, price trends, and spending patterns
                            </p>
                        </div>
                    </div>
                </div>

                <div className="bg-yellow-50 border border-yellow-200 rounded-lg p-4 mb-8">
                    <div className="flex items-center mb-2">
                        <AlertTriangle className="w-5 h-5 text-yellow-600 mr-2" />
                        <h4 className="font-semibold text-yellow-800">Important Notes</h4>
                    </div>
                    <ul className="text-sm text-yellow-700 space-y-1">
                        <li>• Make sure both backend and frontend are running</li>
                        <li>• The backend needs to be accessible on https://localhost:7139</li>
                        <li>• For best OCR results, ensure receipt images are clear and well-lit</li>
                        <li>• Supported image formats: JPG, PNG, JPEG (up to 50MB each)</li>
                    </ul>
                </div>

                <div className="text-center">
                    <button
                        onClick={onGetStarted}
                        className="bg-blue-500 text-white px-8 py-3 rounded-lg text-lg font-semibold hover:bg-blue-600 transition-colors"
                    >
                        Get Started - Upload Your First Receipt
                    </button>
                </div>
            </div>
        </div>
    );
};