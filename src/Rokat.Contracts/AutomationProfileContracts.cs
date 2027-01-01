using Rokat.Contracts.Security;

namespace Rokat.Contracts;

public sealed record AutomationAvatarDto(
    Guid ProfileId,
    long AvatarVersion,
    bool HasAvatar,
    long ProfileVersion,
    ProfileCropDto? AvatarCrop = null);
