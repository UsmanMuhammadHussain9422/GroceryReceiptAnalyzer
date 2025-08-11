import React, { useState, useCallback } from 'react';
import {
  LineChart, Line, XAxis, YAxis, CartesianGrid, Tooltip, Legend,
  ResponsiveContainer, PieChart, Pie, Cell, AreaChart, Area
} from 'recharts';
import {
  Upload, FileText, TrendingUp, ShoppingCart,
  DollarSign, Package, AlertTriangle
} from 'lucide-react';

type Item = {
  name: string;
  category: string;
  price: number;
  quantity: number;
};

type Receipt = {
  id: number;
  store: string;
  date: string;
  total: number;
  items: Item[];
  uploadedFile?: string;
};

type PriceEntry = {
  date: string;
  price: number;
  store: string;
};

const GroceryReceiptAnalyzer = () => {
    const [receipts, setReceipts] = useState([]);
    const [selectedTab, setSelectedTab] = useState('upload');
    const [isProcessing, setIsProcessing] = useState(false);

    // Sample data to simulate processed receipts
    const sampleReceipts = [
        {
            id: 1,
            store: "Walmart",
            date: "2025-01-15",
            total: 87.45,
            items: [
                { name: "Milk", category: "Dairy", price: 3.99, quantity: 2 },
                { name: "Bread", category: "Bakery", price: 2.49, quantity: 1 },
                { name: "Apples", category: "Produce", price: 4.99, quantity: 1 },
                { name: "Chicken Breast", category: "Meat", price: 12.99, quantity: 2 },
                { name: "Rice", category: "Pantry", price: 3.99, quantity: 1 },
                { name: "Bananas", category: "Produce", price: 2.99, quantity: 1 },
                { name: "Eggs", category: "Dairy", price: 4.99, quantity: 1 },
                { name: "Pasta", category: "Pantry", price: 1.99, quantity: 3 }
            ]
        },
        {
            id: 2,
            store: "Target",
            date: "2025-01-20",
            total: 65.32,
            items: [
                { name: "Milk", category: "Dairy", price: 4.29, quantity: 1 },
                { name: "Yogurt", category: "Dairy", price: 5.99, quantity: 1 },
                { name: "Spinach", category: "Produce", price: 3.49, quantity: 1 },
                { name: "Salmon", category: "Meat", price: 15.99, quantity: 1 },
                { name: "Quinoa", category: "Pantry", price: 6.99, quantity: 1 },
                { name: "Tomatoes", category: "Produce", price: 3.99, quantity: 1 },
                { name: "Cheese", category: "Dairy", price: 7.99, quantity: 1 }
            ]
        },
        {
            id: 3,
            store: "Kroger",
            date: "2025-01-25",
            total: 92.18,
            items: [
                { name: "Milk", category: "Dairy", price: 3.79, quantity: 2 },
                { name: "Ground Beef", category: "Meat", price: 8.99, quantity: 2 },
                { name: "Potatoes", category: "Produce", price: 4.99, quantity: 1 },
                { name: "Onions", category: "Produce", price: 2.99, quantity: 1 },
                { name: "Cereal", category: "Pantry", price: 4.99, quantity: 2 },
                { name: "Orange Juice", category: "Beverages", price: 3.99, quantity: 1 },
                { name: "Frozen Pizza", category: "Frozen", price: 5.99, quantity: 2 }
            ]
        },
        {
            id: 4,
            store: "Walmart",
            date: "2025-02-01",
            total: 78.95,
            items: [
                { name: "Milk", category: "Dairy", price: 4.19, quantity: 1 },
                { name: "Chicken Thighs", category: "Meat", price: 9.99, quantity: 1 },
                { name: "Broccoli", category: "Produce", price: 2.99, quantity: 2 },
                { name: "Pasta Sauce", category: "Pantry", price: 2.49, quantity: 3 },
                { name: "Pasta", category: "Pantry", price: 1.99, quantity: 2 },
                { name: "Ice Cream", category: "Frozen", price: 4.99, quantity: 2 }
            ]
        }
    ];

    const handleFileUpload = useCallback((files) => {
        if (files.length === 0) return;

        setIsProcessing(true);

        // Simulate OCR processing time
        setTimeout(() => {
            const newReceipts = sampleReceipts.map((receipt, index) => ({
                ...receipt,
                id: receipts.length + index + 1,
                uploadedFile: files[index % files.length]?.name || `receipt_${index + 1}.jpg`
            }));

            setReceipts(prev => [...prev, ...newReceipts]);
            setIsProcessing(false);
            setSelectedTab('dashboard');
        }, 2000);
    }, [receipts.length]);

    // Analytics calculations
    const totalSpent = receipts.reduce((sum, receipt) => sum + receipt.total, 0);
    const avgPerTrip = receipts.length > 0 ? totalSpent / receipts.length : 0;

    const categorySpending = receipts.reduce((acc, receipt) => {
        receipt.items.forEach(item => {
            acc[item.category] = (acc[item.category] || 0) + item.price * item.quantity;
        });
        return acc;
    }, {});

    const categoryData = Object.entries(categorySpending).map(([category, amount]) => ({
        category,
        amount: Math.round(amount * 100) / 100
    }));

    const spendingOverTime = receipts.map(receipt => ({
        date: receipt.date,
        total: receipt.total,
        store: receipt.store
    }));

    // Price tracking for specific items
    const priceTracking = receipts.reduce((acc, receipt) => {
        receipt.items.forEach(item => {
            if (!acc[item.name]) acc[item.name] = [];
            acc[item.name].push({
                date: receipt.date,
                price: item.price,
                store: receipt.store
            });
        });
        return acc;
    }, {});

    const milkPrices = priceTracking['Milk'] || [];

    const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884D8', '#82CA9D', '#FFC658'];

    const UploadArea = () => (
        <div className="max-w-4xl mx-auto p-6">
            <div className="bg-white rounded-lg shadow-lg p-8">
                <div className="text-center mb-8">
                    <Upload className="w-16 h-16 text-blue-500 mx-auto mb-4" />
                    <h2 className="text-2xl font-bold text-gray-800 mb-2">Upload Grocery Receipts</h2>
                    <p className="text-gray-600">Upload images of your receipts to analyze spending patterns</p>
                </div>

                <div className="border-2 border-dashed border-gray-300 rounded-lg p-8 text-center hover:border-blue-400 transition-colors">
                    <input
                        type="file"
                        multiple
                        accept="image/*"
                        onChange={(e) => handleFileUpload(Array.from(e.target.files))}
                        className="hidden"
                        id="receipt-upload"
                    />
                    <label htmlFor="receipt-upload" className="cursor-pointer">
                        <FileText className="w-12 h-12 text-gray-400 mx-auto mb-4" />
                        <p className="text-lg text-gray-600 mb-2">Click to upload receipt images</p>
                        <p className="text-sm text-gray-400">PNG, JPG up to 10MB each</p>
                    </label>
                </div>

                {isProcessing && (
                    <div className="mt-6 text-center">
                        <div className="inline-block animate-spin rounded-full h-8 w-8 border-b-2 border-blue-500"></div>
                        <p className="mt-2 text-gray-600">Processing receipts with OCR...</p>
                    </div>
                )}

                {receipts.length > 0 && (
                    <div className="mt-6">
                        <button
                            onClick={() => handleFileUpload([])}
                            className="bg-blue-500 text-white px-6 py-3 rounded-lg hover:bg-blue-600 transition-colors"
                        >
                            Load Sample Data ({sampleReceipts.length} receipts)
                        </button>
                    </div>
                )}
            </div>
        </div>
    );

    const Dashboard = () => (
        <div className="max-w-7xl mx-auto p-6">
            <div className="grid grid-cols-1 md:grid-cols-4 gap-6 mb-8">
                <div className="bg-white rounded-lg shadow p-6">
                    <div className="flex items-center">
                        <DollarSign className="w-8 h-8 text-green-500" />
                        <div className="ml-4">
                            <p className="text-sm text-gray-600">Total Spent</p>
                            <p className="text-2xl font-bold text-gray-800">${totalSpent.toFixed(2)}</p>
                        </div>
                    </div>
                </div>

                <div className="bg-white rounded-lg shadow p-6">
                    <div className="flex items-center">
                        <ShoppingCart className="w-8 h-8 text-blue-500" />
                        <div className="ml-4">
                            <p className="text-sm text-gray-600">Total Receipts</p>
                            <p className="text-2xl font-bold text-gray-800">{receipts.length}</p>
                        </div>
                    </div>
                </div>

                <div className="bg-white rounded-lg shadow p-6">
                    <div className="flex items-center">
                        <TrendingUp className="w-8 h-8 text-purple-500" />
                        <div className="ml-4">
                            <p className="text-sm text-gray-600">Avg per Trip</p>
                            <p className="text-2xl font-bold text-gray-800">${avgPerTrip.toFixed(2)}</p>
                        </div>
                    </div>
                </div>

                <div className="bg-white rounded-lg shadow p-6">
                    <div className="flex items-center">
                        <Package className="w-8 h-8 text-orange-500" />
                        <div className="ml-4">
                            <p className="text-sm text-gray-600">Top Category</p>
                            <p className="text-2xl font-bold text-gray-800">
                                {categoryData.length > 0
                                    ? categoryData.reduce((a, b) => a.amount > b.amount ? a : b).category
                                    : 'N/A'}
                            </p>
                        </div>
                    </div>
                </div>
            </div>

            <div className="grid grid-cols-1 lg:grid-cols-2 gap-6 mb-8">
                <div className="bg-white rounded-lg shadow p-6">
                    <h3 className="text-lg font-semibold text-gray-800 mb-4">Spending Over Time</h3>
                    <ResponsiveContainer width="100%" height={300}>
                        <AreaChart data={spendingOverTime}>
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
                                data={categoryData}
                                cx="50%"
                                cy="50%"
                                labelLine={false}
                                label={({ category, amount }) => `${category}: $${amount}`}
                                outerRadius={80}
                                fill="#8884d8"
                                dataKey="amount"
                            >
                                {categoryData.map((entry, index) => (
                                    <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                                ))}
                            </Pie>
                            <Tooltip />
                        </PieChart>
                    </ResponsiveContainer>
                </div>
            </div>

            <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
                <div className="bg-white rounded-lg shadow p-6">
                    <h3 className="text-lg font-semibold text-gray-800 mb-4">Milk Price Tracking</h3>
                    <ResponsiveContainer width="100%" height={300}>
                        <LineChart data={milkPrices}>
                            <CartesianGrid strokeDasharray="3 3" />
                            <XAxis dataKey="date" />
                            <YAxis />
                            <Tooltip />
                            <Legend />
                            <Line type="monotone" dataKey="price" stroke="#8884d8" strokeWidth={2} />
                        </LineChart>
                    </ResponsiveContainer>
                </div>

                <div className="bg-white rounded-lg shadow p-6">
                    <h3 className="text-lg font-semibold text-gray-800 mb-4">Recent Receipts</h3>
                    <div className="space-y-4 max-h-80 overflow-y-auto">
                        {receipts.slice(-5).reverse().map((receipt) => (
                            <div key={receipt.id} className="border border-gray-200 rounded-lg p-4">
                                <div className="flex justify-between items-center mb-2">
                                    <h4 className="font-semibold text-gray-800">{receipt.store}</h4>
                                    <span className="text-lg font-bold text-green-600">${receipt.total.toFixed(2)}</span>
                                </div>
                                <p className="text-sm text-gray-600">{receipt.date}</p>
                                <p className="text-sm text-gray-500">{receipt.items.length} items</p>
                            </div>
                        ))}
                    </div>
                </div>
            </div>
        </div>
    );

    const PriceAlerts = () => {
        const priceChanges = Object.entries(priceTracking)
            .map(([item, prices]) => {
                if (prices.length < 2) return null;
                const latest = prices[prices.length - 1];
                const previous = prices[prices.length - 2];
                const change = ((latest.price - previous.price) / previous.price * 100);
                return { item, latest, previous, change };
            })
            .filter(Boolean)
            .sort((a, b) => Math.abs(b.change) - Math.abs(a.change));

        return (
            <div className="max-w-4xl mx-auto p-6">
                <div className="bg-white rounded-lg shadow p-6">
                    <h2 className="text-2xl font-bold text-gray-800 mb-6 flex items-center">
                        <AlertTriangle className="w-6 h-6 text-yellow-500 mr-2" />
                        Price Change Alerts
                    </h2>

                    <div className="space-y-4">
                        {priceChanges.map(({ item, latest, previous, change }) => (
                            <div key={item} className="border border-gray-200 rounded-lg p-4">
                                <div className="flex justify-between items-center">
                                    <div>
                                        <h3 className="font-semibold text-gray-800">{item}</h3>
                                        <p className="text-sm text-gray-600">
                                            {previous.store} → {latest.store}
                                        </p>
                                    </div>
                                    <div className="text-right">
                                        <p className="text-lg font-bold">
                                            ${previous.price.toFixed(2)} → ${latest.price.toFixed(2)}
                                        </p>
                                        <p className={`text-sm font-semibold ${change > 0 ? 'text-red-600' : 'text-green-600'
                                            }`}>
                                            {change > 0 ? '↑' : '↓'} {Math.abs(change).toFixed(1)}%
                                        </p>
                                    </div>
                                </div>
                            </div>
                        ))}
                    </div>
                </div>
            </div>
        );
    };

    return (
        <div className="min-h-screen bg-gray-100">
            <nav className="bg-white shadow-sm">
                <div className="max-w-7xl mx-auto px-4">
                    <div className="flex justify-between items-center h-16">
                        <h1 className="text-xl font-bold text-gray-800">Grocery Receipt Analyzer</h1>
                        <div className="flex space-x-4">
                            {['upload', 'dashboard', 'alerts'].map((tab) => (
                                <button
                                    key={tab}
                                    onClick={() => setSelectedTab(tab)}
                                    className={`px-4 py-2 rounded-md capitalize ${selectedTab === tab
                                            ? 'bg-blue-500 text-white'
                                            : 'text-gray-600 hover:text-gray-800'
                                        }`}
                                >
                                    {tab}
                                </button>
                            ))}
                        </div>
                    </div>
                </div>
            </nav>

            <main>
                {selectedTab === 'upload' && <UploadArea />}
                {selectedTab === 'dashboard' && receipts.length > 0 && <Dashboard />}
                {selectedTab === 'alerts' && receipts.length > 0 && <PriceAlerts />}

                {selectedTab !== 'upload' && receipts.length === 0 && (
                    <div className="max-w-4xl mx-auto p-6 text-center">
                        <div className="bg-white rounded-lg shadow p-8">
                            <ShoppingCart className="w-16 h-16 text-gray-300 mx-auto mb-4" />
                            <h2 className="text-xl text-gray-600 mb-2">No receipts uploaded yet</h2>
                            <p className="text-gray-500 mb-4">Upload some receipt images to see your analytics</p>
                            <button
                                onClick={() => setSelectedTab('upload')}
                                className="bg-blue-500 text-white px-6 py-3 rounded-lg hover:bg-blue-600 transition-colors"
                            >
                                Upload Receipts
                            </button>
                        </div>
                    </div>
                )}
            </main>
        </div>
    );
};

export default GroceryReceiptAnalyzer;