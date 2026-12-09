using System;

namespace Temnolessk.Gameplay
{
    public enum FirstDayLocation
    {
        Church,
        Casino,
        MayorHouse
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
    }
}
