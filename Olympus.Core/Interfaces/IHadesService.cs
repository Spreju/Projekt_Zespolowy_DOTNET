using Olympus.Core.Entities;

namespace Olympus.Core.Interfaces;

public interface IHadesService
{
    Task<IReadOnlyList<NicZycia>> PobierzWszystkieNiciAsync();
    Task<NicZycia?> PobierzNicAsync(int id);
    Task<NicZycia?> PobierzNicSmiertelnikaAsync(string userId);

    Task<int> SynchronizujSmiertelnikowAsync();
    Task ZmienDlugoscNiciAsync(int id, int nowaDlugosc);
    Task PrzetnijNicAsync(int id);
    Task WydajWyrokAsync(int id, string sedziaUserId, PrzeznaczenieDuszy przeznaczenie, string uzasadnienie);
}