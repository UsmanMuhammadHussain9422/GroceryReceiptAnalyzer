import type { PriceChangeDto } from '../DTOs/PriceChangeDto';
import type { SpendingOverTimeDto } from '../DTOs/SpendingOverTimeDto';
import type { CategorySpendingDto } from '../DTOs/CategorySpendingDto';

export interface AnalyticsDto {
    totalSpent: number;
    totalReceipts: number;
    averagePerTrip: number;
    topCategory: string;
    categorySpending: CategorySpendingDto[];
    spendingOverTime: SpendingOverTimeDto[];
    priceChanges: PriceChangeDto[];
}