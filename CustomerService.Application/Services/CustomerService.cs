using AutoMapper;
using CustomerService.Application.DTOs.Requests;
using CustomerService.Application.DTOs.Responses;
using CustomerService.Application.Interfaces;
using CustomerService.Application.Validations;
using CustomerService.Core.Entities;
using CustomerService.Core.Interfaces;

namespace CustomerService.Application.Services;

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IFileUploadService _fileUploadService;
    private readonly IFileMetadataService _fileMetadataService;
    private readonly IMapper _mapper;

    public CustomerService(
        ICustomerRepository customerRepository,
        IFileUploadService fileUploadService,
        IFileMetadataService fileMetadataService,
        IMapper mapper)
    {
        _customerRepository = customerRepository;
        _fileUploadService = fileUploadService;
        _fileMetadataService = fileMetadataService;
        _mapper = mapper;
    }

    public async Task<Guid> CreateAsync(CreateCustomerDto dto)
    {
        var entity = _mapper.Map<Customer>(dto);

        if (dto.Photo != null)
        {
            if (!ImageValidator.IsValidImage(dto.Photo, out var error))
                throw new Exception(error);

            var uploadResult = await _fileUploadService.SaveCustomerPhotoAsync(dto.Photo);
            var metadata = _fileMetadataService.Extract(dto.Photo);

            entity.ImageUrl = uploadResult.Url;
            entity.ImageFormat = metadata.Format;
            entity.ImageSize = metadata.Size;
        }

        return await _customerRepository.CreateAsync(entity);
    }

    public async Task<CustomerResponseDto> UpdateAsync(UpdateCustomerDto dto)
    {
        var existing = await _customerRepository.GetByIdAsync(dto.Id);
        if (existing == null)
            throw new Exception("Customer not found");

        existing.FirstName = dto.FirstName;
        existing.LastName = dto.LastName;
        existing.Email = dto.Email;
        existing.Phone = dto.Phone;

        if (dto.Photo != null)
        {
            if (!ImageValidator.IsValidImage(dto.Photo, out var error))
                throw new Exception(error);

            if (!string.IsNullOrEmpty(existing.ImageUrl))
            {
                var oldFileName = Path.GetFileName(existing.ImageUrl);
                await _fileUploadService.DeleteAsync(oldFileName);
            }

            var uploadResult = await _fileUploadService.SaveCustomerPhotoAsync(dto.Photo);
            var metadata = _fileMetadataService.Extract(dto.Photo);

            existing.ImageUrl = uploadResult.Url;
            existing.ImageFormat = metadata.Format;
            existing.ImageSize = metadata.Size;
        }

        await _customerRepository.UpdateAsync(existing);
        return _mapper.Map<CustomerResponseDto>(existing);
    }

    public async Task DeleteAsync(Guid id)
    {
        var customer = await _customerRepository.GetByIdAsync(id);
        if (customer == null) return;

        if (!string.IsNullOrEmpty(customer.ImageUrl))
        {
            var fileName = Path.GetFileName(customer.ImageUrl);
            await _fileUploadService.DeleteAsync(fileName);
        }

        await _customerRepository.DeleteAsync(id);
    }

    public async Task<CustomerResponseDto?> GetByIdAsync(Guid id)
    {
        var entity = await _customerRepository.GetByIdAsync(id);
        return entity == null ? null : _mapper.Map<CustomerResponseDto>(entity);
    }

    public async Task<IEnumerable<CustomerResponseDto>> GetAllAsync()
    {
        var entities = await _customerRepository.GetAllAsync();
        return _mapper.Map<IEnumerable<CustomerResponseDto>>(entities);
    }
}
