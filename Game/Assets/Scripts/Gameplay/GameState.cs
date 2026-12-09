using System;

namespace Temnolessk.Gameplay
{
    public enum FirstDayLocation
    {
        Church,
        Casino,
        MayorHouse
    }

    public enum FirstNightLodging
    {
        None,
        Room,
        Stable
    }

    public enum FirstNightLocation
    {
        Unknown,
        Street,
        Room,
        Stable
    }

    /// <summary>Serializable detached copy of the complete game state, format version 1.</summary>
    [Serializable]
    public sealed class GameStateSnapshot
    {
        public int Version;
        public int Gold;
        public int Dexterity;
        public int Day;
        public int LocationsVisited;
        public bool VisitedChurch;
        public bool VisitedCasino;
        public bool VisitedMayorHouse;
        public bool IsIntoxicated;
        public bool CasinoClue;
        public bool CryptFound;
        public bool MayorClue;
        public bool LetterFound;
        public bool IsoldaMet;
        public bool IsoldaInvitation;
        public bool BoxQuestActive;
        public FirstNightLodging Lodging;
        public FirstNightLocation NightLocation;
        public bool NightFightStarted;
        public bool NightWounded;
        public bool HuntersCombatResolved;
        public bool HuntersDefeated;
        public bool AlchemistHelped;
        public bool AlchemistExiled;
    }

    /// <summary>In-memory state for one game; storage is provided by the caller.</summary>
    public sealed class GameState
    {
        public int Gold { get; private set; }
        public int Dexterity { get; private set; }
        public int Day { get; private set; }
        public int LocationsVisited { get; private set; }
        public bool VisitedChurch { get; private set; }
        public bool VisitedCasino { get; private set; }
        public bool VisitedMayorHouse { get; private set; }
        public bool IsFirstDayEvening => Day == 1 && LocationsVisited >= 2;
        public bool IsIntoxicated { get; private set; }
        public bool CasinoClue { get; private set; }
        public bool CryptFound { get; private set; }
        public bool MayorClue { get; private set; }
        public bool LetterFound { get; private set; }
        public bool IsoldaMet { get; private set; }
        public bool IsoldaInvitation { get; private set; }
        public bool BoxQuestActive { get; private set; }
        public FirstNightLodging Lodging { get; private set; }
        public FirstNightLocation NightLocation { get; private set; }
        public bool NightFightStarted { get; private set; }
        public bool NightWounded { get; private set; }
        public bool HuntersCombatResolved { get; private set; }
        public bool HuntersDefeated { get; private set; }
        public bool AlchemistHelped { get; private set; }
        public bool AlchemistExiled { get; private set; }

        public event Action StateChanged;

        // Narrative transitions defer the notification until their node and state agree.
        private int notificationDeferrals;
        private bool notificationPending;

        internal void BeginNarrativeChange()
        {
            notificationDeferrals++;
        }

        internal void EndNarrativeChange()
        {
            if (notificationDeferrals <= 0)
                throw new InvalidOperationException("No narrative change is in progress.");

            notificationDeferrals--;
            if (notificationDeferrals == 0 && notificationPending)
            {
                notificationPending = false;
                StateChanged?.Invoke();
            }
        }

        private void NotifyStateChanged()
        {
            if (notificationDeferrals > 0)
                notificationPending = true;
            else
                StateChanged?.Invoke();
        }

        public GameState()
        {
            ResetNewGame();
        }

        /// <summary>Returns a detached, serializable copy. Does not notify listeners.</summary>
        public GameStateSnapshot ExportState()
        {
            return new GameStateSnapshot
            {
                Version = 1,
                Gold = Gold,
                Dexterity = Dexterity,
                Day = Day,
                LocationsVisited = LocationsVisited,
                VisitedChurch = VisitedChurch,
                VisitedCasino = VisitedCasino,
                VisitedMayorHouse = VisitedMayorHouse,
                IsIntoxicated = IsIntoxicated,
                CasinoClue = CasinoClue,
                CryptFound = CryptFound,
                MayorClue = MayorClue,
                LetterFound = LetterFound,
                IsoldaMet = IsoldaMet,
                IsoldaInvitation = IsoldaInvitation,
                BoxQuestActive = BoxQuestActive,
                Lodging = Lodging,
                NightLocation = NightLocation,
                NightFightStarted = NightFightStarted,
                NightWounded = NightWounded,
                HuntersCombatResolved = HuntersCombatResolved,
                HuntersDefeated = HuntersDefeated,
                AlchemistHelped = AlchemistHelped,
                AlchemistExiled = AlchemistExiled
            };
        }

        /// <summary>Rejects invalid data without mutation; a successful restore notifies once.</summary>
        public bool TryRestoreState(GameStateSnapshot snapshot)
        {
            if (!IsValidSnapshot(snapshot)) return false;

            Gold = snapshot.Gold;
            Dexterity = snapshot.Dexterity;
            Day = snapshot.Day;
            LocationsVisited = snapshot.LocationsVisited;
            VisitedChurch = snapshot.VisitedChurch;
            VisitedCasino = snapshot.VisitedCasino;
            VisitedMayorHouse = snapshot.VisitedMayorHouse;
            IsIntoxicated = snapshot.IsIntoxicated;
            CasinoClue = snapshot.CasinoClue;
            CryptFound = snapshot.CryptFound;
            MayorClue = snapshot.MayorClue;
            LetterFound = snapshot.LetterFound;
            IsoldaMet = snapshot.IsoldaMet;
            IsoldaInvitation = snapshot.IsoldaInvitation;
            BoxQuestActive = snapshot.BoxQuestActive;
            Lodging = snapshot.Lodging;
            NightLocation = snapshot.NightLocation;
            NightFightStarted = snapshot.NightFightStarted;
            NightWounded = snapshot.NightWounded;
            HuntersCombatResolved = snapshot.HuntersCombatResolved;
            HuntersDefeated = snapshot.HuntersDefeated;
            AlchemistHelped = snapshot.AlchemistHelped;
            AlchemistExiled = snapshot.AlchemistExiled;
            NotifyStateChanged();
            return true;
        }

        internal static bool IsValidSnapshot(GameStateSnapshot snapshot)
        {
            if (snapshot == null || snapshot.Version != 1 || snapshot.Gold < 0 ||
                snapshot.Dexterity < 0 || snapshot.Day != 1 || snapshot.LocationsVisited < 0 ||
                snapshot.LocationsVisited > 2) return false;

            int visits = (snapshot.VisitedChurch ? 1 : 0) + (snapshot.VisitedCasino ? 1 : 0) +
                (snapshot.VisitedMayorHouse ? 1 : 0);
            if (snapshot.LocationsVisited != visits) return false;

            if (snapshot.Lodging != FirstNightLodging.None && snapshot.Lodging != FirstNightLodging.Room &&
                snapshot.Lodging != FirstNightLodging.Stable) return false;
            if (snapshot.NightLocation != FirstNightLocation.Unknown &&
                snapshot.NightLocation != FirstNightLocation.Street &&
                snapshot.NightLocation != FirstNightLocation.Room &&
                snapshot.NightLocation != FirstNightLocation.Stable) return false;
            if (snapshot.NightLocation == FirstNightLocation.Street && snapshot.Lodging != FirstNightLodging.None ||
                snapshot.NightLocation == FirstNightLocation.Room && snapshot.Lodging != FirstNightLodging.Room ||
                snapshot.NightLocation == FirstNightLocation.Stable && snapshot.Lodging != FirstNightLodging.Stable)
                return false;
            if (snapshot.HuntersDefeated && (!snapshot.HuntersCombatResolved ||
                !snapshot.AlchemistHelped || !snapshot.AlchemistExiled)) return false;
            if (snapshot.HuntersCombatResolved && !snapshot.AlchemistExiled) return false;
            return snapshot.MayorClue == snapshot.LetterFound && snapshot.NightFightStarted == snapshot.NightWounded;
        }

        public void ResetNewGame()
        {
            Gold = 10;
            Dexterity = 14;
            Day = 1;
            LocationsVisited = 0;
            VisitedChurch = false;
            VisitedCasino = false;
            VisitedMayorHouse = false;
            IsIntoxicated = false;
            CasinoClue = false;
            CryptFound = false;
            MayorClue = false;
            LetterFound = false;
            IsoldaMet = false;
            IsoldaInvitation = false;
            BoxQuestActive = false;
            Lodging = FirstNightLodging.None;
            NightLocation = FirstNightLocation.Unknown;
            NightFightStarted = false;
            NightWounded = false;
            HuntersCombatResolved = false;
            HuntersDefeated = false;
            AlchemistHelped = false;
            AlchemistExiled = false;
            NotifyStateChanged();
        }

        public bool TrySpendGold(int amount)
        {
            if (amount <= 0 || amount > Gold)
                return false;

            Gold -= amount;
            NotifyStateChanged();
            return true;
        }

        public void AddGold(int amount)
        {
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "The amount must be positive.");

            if (amount > int.MaxValue - Gold)
                throw new OverflowException("The gold balance cannot exceed Int32.MaxValue.");

            Gold += amount;
            NotifyStateChanged();
        }

        /// <summary>Books the source story's room or stable and spends its price atomically.</summary>
        public bool TryBookFirstNightLodging(FirstNightLodging lodging)
        {
            int price;
            if (!TryGetLodgingPrice(lodging, out price) || !CanBookFirstNightLodging(lodging))
                return false;

            BeginNarrativeChange();
            try
            {
                if (!TrySpendGold(price)) return false;
                Lodging = lodging;
                NotifyStateChanged();
                return true;
            }
            finally { EndNarrativeChange(); }
        }

        internal bool CanBookFirstNightLodging(FirstNightLodging lodging)
        {
            int price;
            return Lodging == FirstNightLodging.None && NightLocation == FirstNightLocation.Unknown &&
                TryGetLodgingPrice(lodging, out price) && Gold >= price;
        }

        private static bool TryGetLodgingPrice(FirstNightLodging lodging, out int price)
        {
            switch (lodging)
            {
                case FirstNightLodging.Room: price = 8; return true;
                case FirstNightLodging.Stable: price = 3; return true;
                default: price = 0; return false;
            }
        }

        /// <summary>
        /// Records a first visit; this does not decide whether a scene may be entered.
        /// </summary>
        public bool TryRecordFirstVisit(FirstDayLocation location)
        {
            if (Day != 1 || LocationsVisited >= 2)
                return false;

            switch (location)
            {
                case FirstDayLocation.Church:
                    if (VisitedChurch) return false;
                    VisitedChurch = true;
                    break;
                case FirstDayLocation.Casino:
                    if (VisitedCasino) return false;
                    VisitedCasino = true;
                    break;
                case FirstDayLocation.MayorHouse:
                    if (VisitedMayorHouse) return false;
                    VisitedMayorHouse = true;
                    break;
                default:
                    return false;
            }

            LocationsVisited++;
            NotifyStateChanged();
            return true;
        }

        // The story integration records these facts after the corresponding actions.
        public bool RecordRumConsumed()
        {
            if (IsIntoxicated) return false;
            IsIntoxicated = true;
            NotifyStateChanged();
            return true;
        }

        public bool RecordCasinoClue()
        {
            if (CasinoClue) return false;
            CasinoClue = true;
            NotifyStateChanged();
            return true;
        }

        public bool RecordCryptFound()
        {
            if (CryptFound) return false;
            CryptFound = true;
            NotifyStateChanged();
            return true;
        }

        public bool RecordDeaconLetterRead()
        {
            if (MayorClue && LetterFound) return false;
            MayorClue = true;
            LetterFound = true;
            NotifyStateChanged();
            return true;
        }

        public bool RecordIsoldaMet()
        {
            if (IsoldaMet) return false;
            IsoldaMet = true;
            NotifyStateChanged();
            return true;
        }

        public bool RecordInvitationAccepted()
        {
            if (IsoldaInvitation) return false;
            IsoldaInvitation = true;
            NotifyStateChanged();
            return true;
        }

        public bool RecordBoxQuestAccepted()
        {
            if (BoxQuestActive) return false;
            BoxQuestActive = true;
            NotifyStateChanged();
            return true;
        }

        public bool RecordFirstNightLocation()
        {
            if (NightLocation != FirstNightLocation.Unknown) return false;
            switch (Lodging)
            {
                case FirstNightLodging.Room: NightLocation = FirstNightLocation.Room; break;
                case FirstNightLodging.Stable: NightLocation = FirstNightLocation.Stable; break;
                default: NightLocation = FirstNightLocation.Street; break;
            }
            NotifyStateChanged();
            return true;
        }

        /// <summary>Records the two flags set on entry to passage 83 of story_fixed4.</summary>
        public bool RecordNightFightStarted()
        {
            if (NightFightStarted && NightWounded) return false;
            NightFightStarted = true;
            NightWounded = true;
            NotifyStateChanged();
            return true;
        }

        /// <summary>Records the authored hunters outcome once and notifies after all facts are set.</summary>
        public bool TryRecordHuntersCombatResult(bool victory)
        {
            if (HuntersCombatResolved) return false;
            HuntersCombatResolved = true;
            if (victory)
            {
                HuntersDefeated = true;
                AlchemistHelped = true;
            }
            AlchemistExiled = true;
            NotifyStateChanged();
            return true;
        }
    }
}
