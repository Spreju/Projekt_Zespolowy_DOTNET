using Olympus.Core.Entities;

namespace Olympus.Web.Services;

public interface ISadDuszyPdfService
{
    byte[] GenerujAktSadu(NicZycia nic);
}