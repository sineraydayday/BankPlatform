using AutoMapper;
using TransactionService.Application.DTOs.Requests;
using TransactionService.Application.DTOs.Responses;
using Transaction = TransactionService.Core.Entities.Transaction;

namespace TransactionService.Application.Mappings;

public class TransactionProfile : Profile
{
    public TransactionProfile()
    {
        CreateMap<CreateTransactionDto, Transaction>();
        CreateMap<Transaction, TransactionResponseDto>();
    }
}