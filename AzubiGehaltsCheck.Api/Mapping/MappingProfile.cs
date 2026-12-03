using AutoMapper;
using AzubiGehaltsCheck.Api.DTOs;
using AzubiGehaltsCheck.Domain.Entities;
using ProfileEntity = AzubiGehaltsCheck.Domain.Entities.Profile;

namespace AzubiGehaltsCheck.Api.Mapping;

/// <summary>
/// Mapping between the persisted entities and the API DTOs.
/// Both sides use the same property names, so the conventions do the work;
/// only keys, owners and navigation properties are excluded from client input.
/// </summary>
public class MappingProfile : AutoMapper.Profile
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

        // DB -> API (GET /api/Benefit, GET /api/Check, GET /api/admin/AdminBenefit)
        CreateMap<Benefit, BenefitMatchDto>();

        // API -> DB (POST/PUT /api/admin/AdminBenefit)
        CreateMap<BenefitPostDTO, Benefit>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.ValidFrom, o => o.Ignore())
            .ForMember(d => d.Rules, o => o.Ignore());

        CreateMap<BenefitUpdateDTO, Benefit>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.Rules, o => o.Ignore());

        // API -> DB (POST/PUT /api/admin/AdminRules)
        CreateMap<RulePostDTO, Rule>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.BenefitId, o => o.Ignore())
            .ForMember(d => d.Benefit, o => o.Ignore());

        CreateMap<RuleUpdateDTO, Rule>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.Benefit, o => o.Ignore());
    }
}
