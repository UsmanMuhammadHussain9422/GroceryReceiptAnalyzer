import React, { useState, useEffect, useCallback } from 'react';
import { apiService } from './services/api';

// Component imports
import { ReceiptUploader } from './components/ReceiptUploader';
import { Dashboard } from './components/Dashboard';
import { PriceAlerts } from './components/PriceAlerts';
import { ErrorAlert } from './components/ErrorAlert';
import { ConnectionStatus } from './components/ConnectionStatus';
import { StartupGuide } from './components/StartupGuide';

// Custom hooks
import { useReceipts } from './hooks/useReceipts';
import { useAnalytics } from './hooks/useAnalytics';

// Type imports
import type { PriceChangeDto } from './Models/DTOs/PriceChangeDto';

// Tab type definition
type TabType = 'startup' | 'upload' | 'dashboard' | 'alerts';

const App: React.FC = () => {
    // Core state management
    const [activeTab, setActiveTab] = useState<TabType>('startup');
    const [globalError, setGlobalError] = useState<string | null>(null);
    const [priceChangesData, setPriceChangesData] = useState<PriceChangeDto[]>([]);
    const [isPriceChangesLoading, setIsPriceChangesLoading] = useState(false);

    // Custom hooks for data management
    const receiptsHook = useReceipts();
    const analyticsHook = useAnalytics();

    // Derived state
    const hasReceipts = receiptsHook.receipts.length > 0;
    const isDataLoading = receiptsHook.loading || analyticsHook.loading;

    // Auto-navigate from startup if user already has data
    useEffect(() => {
        if (activeTab === 'startup' && hasReceipts) {
            setActiveTab('dashboard');
        }
    }, [activeTab, hasReceipts]);

    // Load price changes when alerts tab is accessed
    useEffect(() => {
        if (activeTab === 'alerts' && hasReceipts) {
            fetchPriceChanges();
        }
    }, [activeTab, hasReceipts]);

    // Price changes data fetcher
    const fetchPriceChanges = useCallback(async () => {
        if (isPriceChangesLoading) return;

        try {
            setIsPriceChangesLoading(true);
            setGlobalError(null);
            const changes = await apiService.getPriceChanges(30);
            setPriceChangesData(changes);
        } catch (error) {
            const errorMessage = error instanceof Error ? error.message : 'Failed to load price changes';
            setGlobalError(errorMessage);
            console.error('Price changes fetch error:', error);
        } finally {
            setIsPriceChangesLoading(false);
        }
    }, [isPriceChangesLoading]);

    // Event handlers
    const handleTabChange = (tab: TabType) => {
        setActiveTab(tab);
        setGlobalError(null); // Clear errors when switching tabs
    };

    const handleGetStarted = () => {
        setActiveTab('upload');
    };

    const handleUploadSuccess = useCallback(() => {
        // Refresh analytics after successful upload
        analyticsHook.loadAnalytics();
        setActiveTab('dashboard');
        setGlobalError(null);
    }, [analyticsHook]);

    const handleReceiptDeletion = useCallback(async (receiptId: number) => {
        try {
            await receiptsHook.deleteReceipt(receiptId);
            // Refresh analytics after deletion
            analyticsHook.loadAnalytics();
            setGlobalError(null);
        } catch (error) {
            const errorMessage = error instanceof Error ? error.message : 'Failed to delete receipt';
            setGlobalError(errorMessage);
        }
    }, [receiptsHook, analyticsHook]);

    const clearGlobalError = () => {
        setGlobalError(null);
    };

    // Tab configuration
    const navigationTabs = [
        { key: 'upload' as const, label: 'Upload Receipts' },
        { key: 'dashboard' as const, label: 'Dashboard' },
        { key: 'alerts' as const, label: 'Price Alerts' }
    ];

    // Render loading state
    const renderLoadingState = (message: string) => (
        <div className="flex items-center justify-center min-h-[400px]">
            <div className="text-center">
                <div className="animate-spin rounded-full h-16 w-16 border-b-2 border-blue-500 mx-auto mb-4"></div>
                <p className="text-gray-600 text-lg">{message}</p>
            </div>
        </div>
    );

    // Render empty state
    const renderEmptyState = (
        icon: string,
        title: string,
        description: string,
        actionLabel: string,
        onAction: () => void
    ) => (
        <div className="flex items-center justify-center min-h-[400px]">
            <div className="text-center max-w-md mx-auto p-8">
                <div className="text-8xl mb-6">{icon}</div>
                <h2 className="text-2xl font-semibold text-gray-800 mb-3">{title}</h2>
                <p className="text-gray-600 mb-6">{description}</p>
                <button
                    onClick={onAction}
                    className="bg-blue-500 hover:bg-blue-600 text-white font-medium py-3 px-6 rounded-lg transition-colors duration-200"
                >
                    {actionLabel}
                </button>
            </div>
        </div>
    );

    // Main render
    return (
        <div className="min-h-screen bg-gray-50">
            {/* Global components */}
            <ErrorAlert error={globalError} onClear={clearGlobalError} />
            <ConnectionStatus />

            {/* Header Navigation */}
            {activeTab !== 'startup' && (
                <header className="bg-white shadow-sm border-b border-gray-200">
                    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
                        <div className="flex justify-between items-center h-16">
                            {/* Logo/Title */}
                            <div className="flex items-center">
                                <h1 className="text-2xl font-bold text-gray-900">
                                    📊 Grocery Receipt Analyzer
                                </h1>
                            </div>

                            {/* Navigation Tabs */}
                            <nav className="flex space-x-1">
                                {navigationTabs.map((tab) => (
                                    <button
                                        key={tab.key}
                                        onClick={() => handleTabChange(tab.key)}
                                        className={`px-4 py-2 rounded-md font-medium transition-colors duration-200 ${activeTab === tab.key
                                                ? 'bg-blue-500 text-white shadow-sm'
                                                : 'text-gray-600 hover:text-gray-900 hover:bg-gray-100'
                                            }`}
                                    >
                                        {tab.label}
                                    </button>
                                ))}
                            </nav>
                        </div>
                    </div>
                </header>
            )}

            {/* Main Content Area */}
            <main className="flex-1">
                {/* Startup Guide */}
                {activeTab === 'startup' && (
                    <div className="py-8">
                        <StartupGuide onGetStarted={handleGetStarted} />
                    </div>
                )}

                {/* Upload Section */}
                {activeTab === 'upload' && (
                    <div className="py-8">
                        <ReceiptUploader onUploadComplete={handleUploadSuccess} />
                    </div>
                )}

                {/* Dashboard Section */}
                {activeTab === 'dashboard' && (
                    <div className="py-8">
                        {isDataLoading ? (
                            renderLoadingState('Loading your spending analytics...')
                        ) : !hasReceipts ? (
                            renderEmptyState(
                                '📊',
                                'No receipts uploaded yet',
                                'Upload your grocery receipts to see detailed analytics, spending patterns, and insights about your shopping habits.',
                                'Upload Your First Receipt',
                                () => handleTabChange('upload')
                            )
                        ) : (
                            <Dashboard
                                analytics={analyticsHook.analytics}
                                receipts={receiptsHook.receipts}
                                onDeleteReceipt={handleReceiptDeletion}
                            />
                        )}
                    </div>
                )}

                {/* Price Alerts Section */}
                {activeTab === 'alerts' && (
                    <div className="py-8">
                        {isPriceChangesLoading ? (
                            renderLoadingState('Analyzing price changes across your receipts...')
                        ) : !hasReceipts ? (
                            renderEmptyState(
                                '🏷️',
                                'No price tracking data available',
                                'Upload multiple receipts containing the same items to track price changes over time and get alerts about significant price movements.',
                                'Upload Receipts to Track Prices',
                                () => handleTabChange('upload')
                            )
                        ) : (
                            <PriceAlerts priceChanges={priceChangesData} />
                        )}
                    </div>
                )}
            </main>

            {/* Footer */}
            <footer className="bg-white border-t border-gray-200 py-4">
                <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
                    <div className="flex justify-between items-center text-sm text-gray-500">
                        <p>© 2025 Grocery Receipt Analyzer</p>
                        <p>
                            {hasReceipts && `${receiptsHook.receipts.length} receipts processed`}
                            {analyticsHook.analytics && ` • $${analyticsHook.analytics.totalSpent?.toFixed(2) || '0.00'} total spent`}
                        </p>
                    </div>
                </div>
            </footer>
        </div>
    );
};

export default App;