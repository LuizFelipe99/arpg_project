using System.Text.Json;
using Arpg.Api.Persistence;
using Arpg.Api.Saves;
using ArpgBase.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Arpg.Api.Chat;

public sealed class ChatItemFinder(ArpgDatabase database)
{
    public async Task<JsonElement?> FindAsync(
        Guid accountId, Guid characterId, Guid itemId, CancellationToken cancellationToken)
    {
        var content = await database.Characters
            .AsNoTracking()
            .Where(character => character.AccountId == accountId
                && character.Id == characterId
                && character.ArchivedAt == null)
            .Select(character => character.Content)
            .FirstOrDefaultAsync(cancellationToken);
        if (content is null)
        {
            return null;
        }

        var save = SaveDocuments.Read<CharacterSave>(content);
        var item = save.Inventory
            .Concat(save.Equipment.Values)
            .Concat(save.ReserveWeaponSet.Values)
            .FirstOrDefault(carriedItem => carriedItem.Id == itemId);
        return item is null ? null : SaveDocuments.ToElement(item);
    }
}
