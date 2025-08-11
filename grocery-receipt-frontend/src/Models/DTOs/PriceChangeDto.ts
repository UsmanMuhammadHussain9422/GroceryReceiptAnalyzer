export interface PriceChangeDto {
    itemName: string;
    previousPrice: number;
    currentPrice: number;
    changePercentage: number;
    previousStore: string;
    currentStore: string;
    previousDate: string;
    currentDate: string;
}
