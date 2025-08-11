import type { ReceiptItemDto } from '../../Models/DTOs/ReceiptItemDto';


export interface ReceiptDto {
    id: number;
    storeName: string;
    date: string;
    total: number;
    imagePath?: string;
    items: ReceiptItemDto[];
}
