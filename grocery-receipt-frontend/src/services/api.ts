import * as signalR from '@microsoft/signalr';
import type { ReceiptDto } from '../Models/DTOs/ReceiptDto';
import type { AnalyticsDto } from '../Models/DTOs/AnalyticsDto';
import type { CreateReceiptDto } from '../Models/DTOs/CreateReceiptDto';
import type { CategorySpendingDto } from '../Models/DTOs/CategorySpendingDto';
import type { SpendingOverTimeDto } from '../Models/DTOs/SpendingOverTimeDto';
import type { PriceChangeDto } from '../Models/DTOs/PriceChangeDto';

const API_BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:7139/api';

class ApiService {
    private hubConnection: signalR.HubConnection | null = null;
    private isConnecting = false;

    constructor() {
        this.initializeSignalR();
    }

    private async initializeSignalR() {
        if (this.isConnecting || this.hubConnection?.state === signalR.HubConnectionState.Connected) {
            return;
        }

        this.isConnecting = true;

        try {
            this.hubConnection = new signalR.HubConnectionBuilder()
                .withUrl(`${API_BASE_URL.replace('/api', '')}/processingHub`, {
                    withCredentials: false,
                    headers: {
                        'Access-Control-Allow-Origin': '*'
                    }
                })
                .withAutomaticReconnect([0, 2000, 10000, 30000])
                .configureLogging(signalR.LogLevel.Information)
                .build();

            this.hubConnection.onreconnecting(() => {
                console.log('SignalR reconnecting...');
            });

            this.hubConnection.onreconnected(() => {
                console.log('SignalR reconnected');
            });

            this.hubConnection.onclose(() => {
                console.log('SignalR connection closed');
            });

            await this.hubConnection.start();
            console.log('SignalR Connected successfully');
        } catch (err) {
            console.warn('SignalR Connection failed (will work without real-time updates):', err);
            this.hubConnection = null;
        } finally {
            this.isConnecting = false;
        }
    }

    private async request(url: string, options: RequestInit = {}): Promise<Response> {
        const fullUrl = url.startsWith('http') ? url : `${API_BASE_URL}${url}`;

        const defaultOptions: RequestInit = {
            headers: {
                'Content-Type': 'application/json',
                ...options.headers,
            },
        };

        try {
            const response = await fetch(fullUrl, { ...defaultOptions, ...options });

            if (!response.ok) {
                let errorMessage = `HTTP ${response.status}: ${response.statusText}`;

                try {
                    const errorData = await response.text();
                    if (errorData) {
                        errorMessage = errorData;
                    }
                } catch (e) {
                    // Ignore parsing errors, use default message
                }

                throw new Error(errorMessage);
            }

            return response;
        } catch (error) {
            if (error instanceof TypeError && error.message.includes('fetch')) {
                throw new Error('Cannot connect to server. Please ensure the backend is running on https://localhost:7139');
            }
            throw error;
        }
    }

    // Receipt endpoints
    async uploadReceipts(files: FileList, onProgress?: (current: number, total: number, message: string) => void): Promise<ReceiptDto[]> {
        const formData = new FormData();

        Array.from(files).forEach(file => {
            formData.append('files', file);
        });

        // Set up progress tracking if SignalR is available
        if (onProgress && this.hubConnection?.state === signalR.HubConnectionState.Connected) {
            this.hubConnection.on('ProcessingProgress', onProgress);

            this.hubConnection.on('ProcessingStarted', (totalFiles: number) => {
                onProgress(0, totalFiles, 'Starting OCR processing...');
            });

            this.hubConnection.on('ProcessingCompleted', (processedCount: number) => {
                onProgress(processedCount, processedCount, 'Processing completed!');
            });

            this.hubConnection.on('ProcessingError', (error: string) => {
                console.error('Processing error:', error);
            });
        }

        try {
            const headers: Record<string, string> = {};

            if (this.hubConnection?.connectionId) {
                headers['SignalR-ConnectionId'] = this.hubConnection.connectionId;
            }

            // Simulate progress if SignalR is not available
            if (!this.hubConnection && onProgress) {
                setTimeout(() => onProgress(0, files.length, 'Starting OCR processing...'), 100);
                setTimeout(() => onProgress(Math.floor(files.length / 2), files.length, 'Processing receipts...'), 1000);
                setTimeout(() => onProgress(files.length, files.length, 'Almost done...'), 2000);
            }

            const response = await fetch(`${API_BASE_URL}/receipts/upload`, {
                method: 'POST',
                body: formData,
                headers,
            });

            if (!response.ok) {
                throw new Error(`Upload failed: ${response.statusText}`);
            }

            const result = await response.json();
            return result;
        } finally {
            // Clean up SignalR event handlers
            if (this.hubConnection) {
                this.hubConnection.off('ProcessingProgress');
                this.hubConnection.off('ProcessingStarted');
                this.hubConnection.off('ProcessingCompleted');
                this.hubConnection.off('ProcessingError');
            }
        }
    }

    async createReceipt(receipt: CreateReceiptDto): Promise<ReceiptDto> {
        const response = await this.request('/receipts', {
            method: 'POST',
            body: JSON.stringify(receipt),
        });

        return await response.json();
    }

    async getReceipts(skip: number = 0, take: number = 50): Promise<ReceiptDto[]> {
        const response = await this.request(`/receipts?skip=${skip}&take=${take}`);
        return await response.json();
    }

    async getReceipt(id: number): Promise<ReceiptDto> {
        const response = await this.request(`/receipts/${id}`);
        return await response.json();
    }

    async deleteReceipt(id: number): Promise<void> {
        await this.request(`/receipts/${id}`, {
            method: 'DELETE',
        });
    }

    // Analytics endpoints
    async getAnalytics(): Promise<AnalyticsDto> {
        const response = await this.request('/analytics');
        return await response.json();
    }

    async getCategorySpending(): Promise<CategorySpendingDto[]> {
        const response = await this.request('/analytics/category-spending');
        return await response.json();
    }

    async getSpendingOverTime(startDate?: string, endDate?: string): Promise<SpendingOverTimeDto[]> {
        let url = '/analytics/spending-over-time';
        const params = new URLSearchParams();

        if (startDate) params.append('startDate', startDate);
        if (endDate) params.append('endDate', endDate);

        if (params.toString()) {
            url += `?${params.toString()}`;
        }

        const response = await this.request(url);
        return await response.json();
    }

    async getPriceChanges(days: number = 30): Promise<PriceChangeDto[]> {
        const response = await this.request(`/analytics/price-changes?days=${days}`);
        return await response.json();
    }

    async getPriceTracking(itemName?: string): Promise<any[]> {
        let url = '/analytics/price-tracking';
        if (itemName) {
            url += `?itemName=${encodeURIComponent(itemName)}`;
        }

        const response = await this.request(url);
        return await response.json();
    }

    // Connection health check
    async checkConnection(): Promise<boolean> {
        try {
            console.log("Checking Connection: " + `${API_BASE_URL}/analytics/health/`);
            const response = await fetch(`${API_BASE_URL}/analytics/health/`, {
                method: 'GET',
                timeout: 5000,
            } as any);
            return response.ok;
        } catch {
            return false;
        }
    }

    // Clean up SignalR connection
    dispose() {
        if (this.hubConnection) {
            this.hubConnection.stop();
        }
    }
}

export const apiService = new ApiService();