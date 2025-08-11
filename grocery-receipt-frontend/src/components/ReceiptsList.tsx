import React from 'react';
import { useReceipts } from '../hooks/useReceipts';

export const ReceiptsList: React.FC = () => {
    const { receipts, loading, error, deleteReceipt, loadReceipts } = useReceipts();

    if (loading) return <p>Loading receipts...</p>;
    if (error) return <p className="text-red-600">Error: {error}</p>;
    if (receipts.length === 0) return <p>No receipts found.</p>;

    return (
        <div>
            <h2 className="text-xl font-semibold mb-4">Receipts</h2>
            <button onClick={() => loadReceipts()} className="btn mb-4">Reload</button>
            <ul>
                {receipts.map(r => (
                    <li key={r.id} className="border rounded p-3 mb-3 flex justify-between items-center">
                        <div>
                            <p><strong>{r.storeName}</strong> - {new Date(r.date).toLocaleDateString()}</p>
                            <p>Total: ${r.total.toFixed(2)}</p>
                        </div>
                        <button
                            onClick={() => deleteReceipt(r.id)}
                            className="btn btn-danger"
                        >
                            Delete
                        </button>
                    </li>
                ))}
            </ul>
        </div>
    );
};