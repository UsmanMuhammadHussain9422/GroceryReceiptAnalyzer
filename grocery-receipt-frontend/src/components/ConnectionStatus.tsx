import React, { useState, useEffect } from 'react';
import { Wifi, WifiOff, RefreshCw } from 'lucide-react';
import { apiService } from '../services/api';

export const ConnectionStatus: React.FC = () => {
    const [isConnected, setIsConnected] = useState<boolean | null>(null);
    const [isChecking, setIsChecking] = useState(false);

    const checkConnection = async () => {
        setIsChecking(true);
        try {
            const connected = await apiService.checkConnection();
            setIsConnected(connected);
        } catch {
            setIsConnected(false);
        } finally {
            setIsChecking(false);
        }
    };

    useEffect(() => {
        checkConnection();

        // Check connection every 30 seconds
        const interval = setInterval(checkConnection, 30000);

        return () => clearInterval(interval);
    }, []);

    if (isConnected === null) {
        return null; // Don't show anything while initial check is in progress
    }

    return (
        <div className={`fixed top-20 right-4 p-3 rounded-lg shadow-lg z-40 ${isConnected ? 'bg-green-50 border border-green-200' : 'bg-red-50 border border-red-200'
            }`}>
            <div className="flex items-center space-x-2">
                {isConnected ? (
                    <Wifi className="w-4 h-4 text-green-600" />
                ) : (
                    <WifiOff className="w-4 h-4 text-red-600" />
                )}

                <span className={`text-sm ${isConnected ? 'text-green-700' : 'text-red-700'}`}>
                    {isConnected ? 'Connected to API' : 'API Disconnected'}
                </span>

                <button
                    onClick={checkConnection}
                    disabled={isChecking}
                    className={`p-1 rounded hover:bg-opacity-80 ${isConnected ? 'hover:bg-green-100' : 'hover:bg-red-100'
                        }`}
                    title="Check connection"
                >
                    <RefreshCw className={`w-3 h-3 ${isChecking ? 'animate-spin' : ''} ${isConnected ? 'text-green-600' : 'text-red-600'
                        }`} />
                </button>
            </div>

            {!isConnected && (
                <div className="mt-2 text-xs text-red-600">
                    <p>Make sure the backend is running on:</p>
                    <code className="bg-red-100 px-1 rounded">https://localhost:7139</code>
                </div>
            )}
        </div>
    );
};