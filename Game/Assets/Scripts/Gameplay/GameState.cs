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

    /// <summary>State for one new game; it is kept in memory, not saved to disk.</summary>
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
    }
}
