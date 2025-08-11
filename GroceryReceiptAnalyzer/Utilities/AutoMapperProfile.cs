using AutoMapper;
using GroceryReceiptAnalyzer.Models.Entities;
using GroceryReceiptAnalyzer.Models.DTOs;

namespace GroceryReceiptAnalyzer.Utilities
{
    public class AutoMapperProfile : Profile
    {
        public AutoMapperProfile()
        {
            CreateMap<Receipt, ReceiptDto>()
                .ForMember(dest => dest.StoreName, opt => opt.MapFrom(src => src.Store.Name))
                .ForMember(dest => dest.Items, opt => opt.MapFrom(src => src.Items));

            CreateMap<ReceiptItem, ReceiptItemDto>()
                .ForMember(dest => dest.TotalPrice, opt => opt.MapFrom(src => src.Price * src.Quantity));

            CreateMap<CreateReceiptDto, Receipt>()
                .ForMember(dest => dest.Items, opt => opt.Ignore())
                .ForMember(dest => dest.Store, opt => opt.Ignore())
                .ForMember(dest => dest.StoreId, opt => opt.Ignore());

            CreateMap<CreateReceiptItemDto, ReceiptItem>();
        }
    }
}