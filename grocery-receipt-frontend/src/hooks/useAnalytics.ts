import { useState, useEffect } from 'react';
import { apiService } from '../services/api';
import type { AnalyticsDto } from '../Models/DTOs/AnalyticsDto';

export const useAnalytics = () => {
    const [analytics, setAnalytics] = useState<AnalyticsDto | null>(null);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState<string | null>(null);

    const loadAnalytics = async () => {
        try {
            setLoading(true);
            setError(null);
            const data = await apiService.getAnalytics();
            setAnalytics(data);
        } catch (err) {
            setError(err instanceof Error ? err.message : 'Failed to load analytics');
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadAnalytics();
    }, []);

    return {
        analytics,
        loading,
        error,
        loadAnalytics,
    };
};