import React from 'react';
import { useAnalytics } from '../hooks/useAnalytics';

export const AnalyticsDashboard: React.FC = () => {
    const { analytics, loading, error } = useAnalytics();

    if (loading) return <p>Loading analytics...</p>;
    if (error) return <p className="text-red-600">Error: {error}</p>;
    if (!analytics) return <p>No analytics data available.</p>;

    return (
        <div>
            <h2 className="text-xl font-semibold mb-4">Analytics</h2>
            <p>Total Spent: ${analytics.totalSpent.toFixed(2)}</p>
            <p>Total Receipts: {analytics.totalReceipts}</p>
            <p>Average per Trip: ${analytics.averagePerTrip.toFixed(2)}</p>
            <p>Top Category: {analytics.topCategory}</p>

            <h3 className="mt-6 font-semibold">Category Spending</h3>
            <ul>
                {analytics.categorySpending.map(cat => (
                    <li key={cat.category}>
                        {cat.category}: ${cat.amount.toFixed(2)}
                    </li>
                ))}
            </ul>

            {/* You could add charts here if desired */}
        </div>
    );
};
