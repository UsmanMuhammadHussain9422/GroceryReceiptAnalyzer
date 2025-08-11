import React from 'react';
import { AlertTriangle, X } from 'lucide-react';

interface ErrorAlertProps {
    error: string | null;
    onClear: () => void;
}

export const ErrorAlert: React.FC<ErrorAlertProps> = ({ error, onClear }) => {
    if (!error) return null;

    return (
        <div className="fixed top-4 right-4 bg-red-50 border border-red-200 rounded-lg p-4 shadow-lg z-50 max-w-md">
            <div className="flex items-center justify-between">
                <div className="flex items-center">
                    <AlertTriangle className="w-5 h-5 text-red-500 mr-2" />
                    <span className="text-red-700 text-sm">{error}</span>
                </div>
                <button onClick={onClear} className="text-red-500 hover:text-red-700">
                    <X className="w-4 h-4" />
                </button>
            </div>
        </div>
    );
};