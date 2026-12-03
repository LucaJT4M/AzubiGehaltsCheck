using AutoMapper;
using AzubiGehaltsCheck.Api.DTOs;
using ProfileEntity = AzubiGehaltsCheck.Domain.Entities.Profile;

namespace AzubiGehaltsCheck.Api.Mapping;

/// <summary>
/// Mapping between the persisted profile and the API DTOs.
/// Both sides use the same property names, so the conventions do the work;
/// only the key and the owner are excluded from client input.
/// </summary>
public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // DB -> API (GET /api/profil)
        CreateMap<ProfileEntity, UpdateProfileRequest>();

        // API -> DB (PUT /api/profil)
        CreateMap<UpdateProfileRequest, ProfileEntity>()
            // A client must never choose the primary key or the owner;
            // the owner comes from the JWT in the controller.
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.UserId, o => o.Ignore());
    }
}
