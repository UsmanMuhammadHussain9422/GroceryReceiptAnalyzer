import React from 'react';
import { XAxis, YAxis, CartesianGrid, Tooltip, ResponsiveContainer, PieChart, Pie, Cell, AreaChart, Area } from 'recharts';
import { TrendingUp, ShoppingCart, DollarSign, Package, Trash2 } from 'lucide-react';
import type { AnalyticsDto} from '../Models/DTOs/AnalyticsDto';
import type { ReceiptDto } from '../Models/DTOs/ReceiptDto';

interface DashboardProps {
    analytics: AnalyticsDto | null;
    receipts: ReceiptDto[];
    onDeleteReceipt: (id: number) => void;
}

export const Dashboard: React.FC<DashboardProps> = ({ analytics, receipts, onDeleteReceipt }) => {
    if (!analytics) {
        return (
            <div className="max-w-4xl mx-auto p-6 text-center">
                <div className="bg-white rounded-lg shadow p-8">
                    <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-blue-500 mx-auto mb-4"></div>
                    <p className="text-gray-600">Loading analytics...</p>
                </div>
            </div>
        );
    }

    return (
        <div className="max-w-7xl mx-auto p-6">
            {/* Stats Cards */}
            <div className="grid grid-cols-1 md:grid-cols-4 gap-6 mb-8">
                <div className="bg-white rounded-lg shadow p-6">
                    <div className="flex items-center">
                        <DollarSign className="w-8 h-8 text-green-500" />
                        <div className="ml-4">
                            <p className="text-sm text-gray-600">Total Spent</p>
                            <p className="text-2xl font-bold text-gray-800">${analytics.totalSpent?.toFixed(2) || '0.00'}</p>
                        </div>
                    </div>
                </div>

                <div className="bg-white rounded-lg shadow p-6">
                    <div className="flex items-center">
                        <ShoppingCart className="w-8 h-8 text-blue-500" />
                        <div className="ml-4">
                            <p className="text-sm text-gray-600">Total Receipts</p>
                            <p className="text-2xl font-bold text-gray-800">{analytics.totalReceipts || 0}</p>
                        </div>
                    </div>
                </div>

                <div className="bg-white rounded-lg shadow p-6">
                    <div className="flex items-center">
                        <TrendingUp className="w-8 h-8 text-purple-500" />
                        <div className="ml-4">
                            <p className="text-sm text-gray-600">Avg per Trip</p>
                            <p className="text-2xl font-bold text-gray-800">${analytics.averagePerTrip?.toFixed(2) || '0.00'}</p>
                        </div>
                    </div>
                </div>

                <div className="bg-white rounded-lg shadow p-6">
                    <div className="flex items-center">
                        <Package className="w-8 h-8 text-orange-500" />
                        <div className="ml-4">
                            <p className="text-sm text-gray-600">Top Category</p>
                            <p className="text-2xl font-bold text-gray-800">{analytics.topCategory || 'N/A'}</p>
                        </div>
                    </div>
                </div>
            </div>

            {/* Charts */}
            <div className="grid grid-cols-1 lg:grid-cols-2 gap-6 mb-8">
                <div className="bg-white rounded-lg shadow p-6">
                    <h3 className="text-lg font-semibold text-gray-800 mb-4">Spending Over Time</h3>
                    <ResponsiveContainer width="100%" height={300}>
                        <AreaChart data={analytics.spendingOverTime || []}>
                            <CartesianGrid strokeDasharray="3 3" />
                            <XAxis dataKey="date" />
                            <YAxis />
                            <Tooltip />
                            <Area type="monotone" dataKey="total" stroke="#8884d8" fill="#8884d8" fillOpacity={0.3} />
                        </AreaChart>
                    </ResponsiveContainer>
                </div>

                <div className="bg-white rounded-lg shadow p-6">
                    <h3 className="text-lg font-semibold text-gray-800 mb-4">Spending by Category</h3>
                    <ResponsiveContainer width="100%" height={300}>
                        <PieChart>
                            <Pie
                                data={analytics.categorySpending || []}
                                cx="50%"
                                cy="50%"
                                labelLine={false}
                                label={({ category, amount }) => `${category}: $${amount?.toFixed(2)}`}
                                outerRadius={80}
                                fill="#8884d8"
                                dataKey="amount"
                            >
                                {(analytics.categorySpending || []).map((entry, index) => (
                                    <Cell key={`cell-${index}`} fill={`hsl(${index * 45}, 70%, 60%)`} />
                                ))}
                            </Pie>
                            <Tooltip />
                        </PieChart>
                    </ResponsiveContainer>
                </div>
            </div>

            {/* Recent Receipts */}
            <div className="bg-white rounded-lg shadow p-6">
                <h3 className="text-lg font-semibold text-gray-800 mb-4">Recent Receipts</h3>
                <div className="space-y-4 max-h-96 overflow-y-auto">
                    {receipts.slice(0, 10).map((receipt) => (
                        <div key={receipt.id} className="border border-gray-200 rounded-lg p-4">
                            <div className="flex justify-between items-center mb-2">
                                <h4 className="font-semibold text-gray-800">{receipt.storeName}</h4>
                                <div className="flex items-center space-x-2">
                                    <span className="text-lg font-bold text-green-600">${receipt.total?.toFixed(2)}</span>
                                    <button
                                        onClick={() => onDeleteReceipt(receipt.id)}
                                        className="text-red-500 hover:text-red-700 p-1"
                                        title="Delete receipt"
                                    >
                                        <Trash2 className="w-4 h-4" />
                                    </button>
                                </div>
                            </div>
                            <p className="text-sm text-gray-600">{new Date(receipt.date).toLocaleDateString()}</p>
                            <p className="text-sm text-gray-500">{receipt.items?.length || 0} items</p>
                        </div>
                    ))}
                </div>
            </div>
        </div>
    );
};