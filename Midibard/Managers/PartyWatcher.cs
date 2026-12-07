// Copyright (C) 2022 akira0245
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU Affero General Public License for more details.
//
// You should have received a copy of the GNU Affero General Public License
// along with this program.  If not, see https://github.com/akira0245/MidiBard/blob/master/LICENSE.
//
// This code is written by akira0245 and was originally used in the MidiBard project. Any usage of this code must prominently credit the author, akira0245, and indicate that it was originally used in the MidiBard project.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;

using Dalamud.Plugin.Services;
using Dalamud.Utility;

using static FFXIVClientStructs.FFXIV.Client.Game.HousingTerritory.Delegates;

namespace MidiBard.Managers;

public class PartyWatcher : IDisposable
{
    public record PartyMemberInfo(string Name, uint EntityId, ulong ContentId, uint WorldId, string World, uint ClassJobId, byte Level);

    public sealed record PartySnapshot(ImmutableArray<PartyMemberInfo> Members, bool IsInParty, bool IsPartyLeader);

    /// <summary>
    /// Get the PartyList
    /// </summary>
    public ImmutableArray<PartyMemberInfo> PartyMembers => _snapshot.Members;

    /// <summary>
    /// Are we in a party
    /// </summary>
    public bool IsInParty => _snapshot.IsInParty;

    /// <summary>
    /// Indicates if we are the partylead
    /// </summary>
    public bool IsPartyLeader => _snapshot.IsPartyLeader;

    private static readonly PartySnapshot EmptySnapshot = new(ImmutableArray<PartyMemberInfo>.Empty, false, false);
    private volatile PartySnapshot _snapshot = EmptySnapshot;

    private static readonly Lazy<PartyWatcher> _instance = new(() => new PartyWatcher());
    public static PartyWatcher Instance => _instance.Value;
    private bool started { get; set; } = false;

    private PartyWatcher() { }

    /// <summary>
    /// Start the singleton
    /// </summary>
    public void Start()
    {
        if (started)
            return;
        api.Framework.Update += Framework_Update;
        started = true;
    }

    /// <summary>
    /// Stop the singleton and cleanup
    /// </summary>
    public void Dispose()
    {
        if (!started) return;
        api.Framework.Update -= Framework_Update;
    }

    /// <summary>
    /// Called by Frameowrk Update
    /// </summary>
    /// <param name="framework"></param>
    private void Framework_Update(IFramework framework)
    {
        var list = api.PartyList;
        var isInParty = list.Length > 1;

        var members = list
            .Select(m => new PartyMemberInfo(
                m.Name.TextValue,
                m.EntityId,
                m.ContentId,
                m.World.RowId,
                m.World.ValueNullable?.Name.ToDalamudString().TextValue ?? "",
                m.ClassJob.RowId,
                m.Level))
            .ToImmutableArray();

        var leaderIdx = (int)list.PartyLeaderIndex;
        var isLeader = isInParty
                       && leaderIdx < list.Length
                       && list[leaderIdx]?.ContentId == api.Player.ContentId;

        _snapshot = new PartySnapshot(members, isInParty, isLeader);
    }
}
