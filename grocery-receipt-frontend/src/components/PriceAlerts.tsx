import React from 'react';
import { AlertTriangle, Package } from 'lucide-react';
import type { PriceChangeDto } from '../Models/DTOs/PriceChangeDto';

interface PriceAlertsProps {
    priceChanges: PriceChangeDto[];
}

export const PriceAlerts: React.FC<PriceAlertsProps> = ({ priceChanges }) => (
    <div className="max-w-4xl mx-auto p-6">
        <div className="bg-white rounded-lg shadow p-6">
            <h2 className="text-2xl font-bold text-gray-800 mb-6 flex items-center">
                <AlertTriangle className="w-6 h-6 text-yellow-500 mr-2" />
                Price Change Alerts
            </h2>

            {priceChanges.length === 0 ? (
                <div className="text-center py-8">
                    <Package className="w-16 h-16 text-gray-300 mx-auto mb-4" />
                    <p className="text-gray-500">No price changes detected yet</p>
                    <p className="text-sm text-gray-400 mt-2">Upload more receipts to track price changes over time</p>
                </div>
            ) : (
                <div className="space-y-4">
                    {priceChanges.map((change, index) => (
                        <div key={`${change.itemName}-${index}`} className="border border-gray-200 rounded-lg p-4">
                            <div className="flex justify-between items-center">
                                <div>
                                    <h3 className="font-semibold text-gray-800">{change.itemName}</h3>
                                    <p className="text-sm text-gray-600">
                                        {change.previousStore} → {change.currentStore}
                                    </p>
                                    <p className="text-xs text-gray-500">
                                        {new Date(change.previousDate).toLocaleDateString()} → {new Date(change.currentDate).toLocaleDateString()}
                                    </p>
                                </div>
                                <div className="text-right">
                                    <p className="text-lg font-bold">
                                        ${change.previousPrice?.toFixed(2)} → ${change.currentPrice?.toFixed(2)}
                                    </p>
                                    <p className={`text-sm font-semibold ${change.changePercentage > 0 ? 'text-red-600' : 'text-green-600'
                                        }`}>
                                        {change.changePercentage > 0 ? '↑' : '↓'} {Math.abs(change.changePercentage)?.toFixed(1)}%
                                    </p>
                                </div>
                            </div>
                        </div>
                    ))}
                </div>
            )}
        </div>
    </div>
);
