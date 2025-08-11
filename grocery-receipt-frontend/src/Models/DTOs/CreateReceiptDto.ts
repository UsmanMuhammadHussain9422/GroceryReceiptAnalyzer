import type { CreateReceiptItemDto } from './CreateReceiptItemDto';

export interface CreateReceiptDto {
    storeName: string;
    date: string;
    total: number;
    items: CreateReceiptItemDto[];
}
