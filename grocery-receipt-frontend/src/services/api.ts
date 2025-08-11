import * as signalR from '@microsoft/signalr';
import type { ReceiptDto } from '../Models/DTOs/ReceiptDto';
import type { AnalyticsDto } from '../Models/DTOs/AnalyticsDto';
import type { CreateReceiptDto } from '../Models/DTOs/CreateReceiptDto';
import type { CategorySpendingDto } from '../Models/DTOs/CategorySpendingDto';
import type { SpendingOverTimeDto } from '../Models/DTOs/SpendingOverTimeDto';
import type { PriceChangeDto } from '../Models/DTOs/PriceChangeDto';

const API_BASE_URL = process.env.REACT_APP_API_URL || 'https://localhost:7139/api';
class ApiService {
    private hubConnection: signalR.HubConnection | null = null;

    constructor() {
        this.initializeSignalR();
    }

    private async initializeSignalR() {
        this.hubConnection = new signalR.HubConnectionBuilder()
            .withUrl(`${API_BASE_URL.replace('/api', '')}/processingHub`)
            .withAutomaticReconnect()
            .build();

        try {
            await this.hubConnection.start();
            console.log('SignalR Connected');
        } catch (err) {
            console.error('SignalR Connection Error: ', err);
        }
    }

    // Receipt endpoints
    async uploadReceipts(files: FileList, onProgress?: (current: number, total: number, message: string) => void): Promise<ReceiptDto[]> {
        const formData = new FormData();

        Array.from(files).forEach(file => {
            formData.append('files', file);
        });

        // Set up progress tracking
        if (onProgress && this.hubConnection) {
            this.hubConnection.on('ProcessingProgress', onProgress);

            const connectionId = this.hubConnection.connectionId;
            if (connectionId) {
                formData.append('connectionId', connectionId);
            }
        }

        try {
            const response = await fetch(`${API_BASE_URL}/receipts/upload`, {
                method: 'POST',
                body: formData,
                headers: this.hubConnection?.connectionId ?
                    { 'SignalR-ConnectionId': this.hubConnection.connectionId } : {}
            });

            if (!response.ok) {
                throw new Error(`HTTP error! status: ${response.status}`);
            }

            const result = await response.json();
            return result;
        } finally {
            // Clean up SignalR event handlers
            if (this.hubConnection) {
                this.hubConnection.off('ProcessingProgress');
            }
        }
    }

    async createReceipt(receipt: CreateReceiptDto): Promise<ReceiptDto> {
        const response = await fetch(`${API_BASE_URL}/receipts`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
            },
            body: JSON.stringify(receipt),
        });

        if (!response.ok) {
            throw new Error(`HTTP error! status: ${response.status}`);
        }

        return await response.json();
    }

    async getReceipts(skip: number = 0, take: number = 50): Promise<ReceiptDto[]> {
        const response = await fetch(`${API_BASE_URL}/receipts?skip=${skip}&take=${take}`);

        if (!response.ok) {
            throw new Error(`HTTP error! status: ${response.status}`);
        }

        return await response.json();
    }

    async getReceipt(id: number): Promise<ReceiptDto> {
        const response = await fetch(`${API_BASE_URL}/receipts/${id}`);

        if (!response.ok) {
            throw new Error(`HTTP error! status: ${response.status}`);
        }

        return await response.json();
    }

    async deleteReceipt(id: number): Promise<void> {
        const response = await fetch(`${API_BASE_URL}/receipts/${id}`, {
            method: 'DELETE',
        });

        if (!response.ok) {
            throw new Error(`HTTP error! status: ${response.status}`);
        }
    }

    // Analytics endpoints
    async getAnalytics(): Promise<AnalyticsDto> {
        const response = await fetch(`${API_BASE_URL}/analytics`);

        if (!response.ok) {
            throw new Error(`HTTP error! status: ${response.status}`);
        }

        return await response.json();
    }

    async getCategorySpending(): Promise<CategorySpendingDto[]> {
        const response = await fetch(`${API_BASE_URL}/analytics/category-spending`);

        if (!response.ok) {
            throw new Error(`HTTP error! status: ${response.status}`);
        }

        return await response.json();
    }

    async getSpendingOverTime(startDate?: string, endDate?: string): Promise<SpendingOverTimeDto[]> {
        let url = `${API_BASE_URL}/analytics/spending-over-time`;
        const params = new URLSearchParams();

        if (startDate) params.append('startDate', startDate);
        if (endDate) params.append('endDate', endDate);

        if (params.toString()) {
            url += `?${params.toString()}`;
        }

        const response = await fetch(url);

        if (!response.ok) {
            throw new Error(`HTTP error! status: ${response.status}`);
        }

        return await response.json();
    }

    async getPriceChanges(days: number = 30): Promise<PriceChangeDto[]> {
        const response = await fetch(`${API_BASE_URL}/analytics/price-changes?days=${days}`);

        if (!response.ok) {
            throw new Error(`HTTP error! status: ${response.status}`);
        }

        return await response.json();
    }

    // SignalR event handlers
    onProcessingStarted(callback: (totalFiles: number) => void) {
        if (this.hubConnection) {
            this.hubConnection.on('ProcessingStarted', callback);
        }
    }

    onProcessingCompleted(callback: (processedCount: number) => void) {
        if (this.hubConnection) {
            this.hubConnection.on('ProcessingCompleted', callback);
        }
    }

    onProcessingError(callback: (error: string) => void) {
        if (this.hubConnection) {
            this.hubConnection.on('ProcessingError', callback);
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