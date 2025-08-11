import { useState, useEffect } from 'react';
import { apiService } from '../services/api';
import { type ReceiptDto } from '../Models/DTOs/ReceiptDto';

export const useReceipts = () => {
    const [receipts, setReceipts] = useState<ReceiptDto[]>([]);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState<string | null>(null);

    const loadReceipts = async (skip: number = 0, take: number = 50) => {
        try {
            setLoading(true);
            setError(null);
            const data = await apiService.getReceipts(skip, take);
            setReceipts(data);
        } catch (err) {
            setError(err instanceof Error ? err.message : 'Failed to load receipts');
        } finally {
            setLoading(false);
        }
    };

    const uploadReceipts = async (files: FileList, onProgress?: (current: number, total: number, message: string) => void) => {
        try {
            setLoading(true);
            setError(null);
            const newReceipts = await apiService.uploadReceipts(files, onProgress);
            setReceipts(prev => [...newReceipts, ...prev]);
            return newReceipts;
        } catch (err) {
            setError(err instanceof Error ? err.message : 'Failed to upload receipts');
            throw err;
        } finally {
            setLoading(false);
        }
    };

    const deleteReceipt = async (id: number) => {
        try {
            await apiService.deleteReceipt(id);
            setReceipts(prev => prev.filter(r => r.id !== id));
        } catch (err) {
            setError(err instanceof Error ? err.message : 'Failed to delete receipt');
            throw err;
        }
    };

    useEffect(() => {
        loadReceipts();
    }, []);

    return {
        receipts,
        loading,
        error,
        loadReceipts,
        uploadReceipts,
        deleteReceipt,
    };
};
