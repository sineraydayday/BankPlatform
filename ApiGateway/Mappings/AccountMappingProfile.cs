using AutoMapper;
using ApiGateway.Models.External;
using ApiGateway.Models.Responses;

namespace ApiGateway.Mappings;

public class AccountMappingProfile : Profile
{
    public AccountMappingProfile()
    {
        CreateMap<CustomerServiceResponse, CustomerInfo>()
            .ForMember(dest => dest.Name, opt => opt.MapFrom(src => $"{src.FirstName} {src.LastName}"));

        CreateMap<TransactionServiceResponse, TransactionInfo>();

        CreateMap<List<DocumentServiceResponse>, DocumentStatus>()
            .ForMember(dest => dest.TotalDocuments, opt => opt.MapFrom(src => src.Count))
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Count >= 2 ? "Complete" : "Incomplete"));

        CreateMap<CreateTransactionRequest, CreateTransactionRequest>();
    }
}
