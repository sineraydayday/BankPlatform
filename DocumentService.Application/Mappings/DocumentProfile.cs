using AutoMapper;
using DocumentService.Application.DTOs.Requests;
using DocumentService.Application.DTOs.Responses;
using DocumentService.Core.Entities;

namespace DocumentService.Application.Mappings;

public class DocumentProfile : Profile
{
    public DocumentProfile()
    {
        CreateMap<UploadDocumentDto, Document>();
        CreateMap<Document, DocumentResponseDto>();
    }
}