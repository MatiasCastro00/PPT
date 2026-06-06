using System;
using System.Collections;
using RPSZombie.Audio;
using RPSZombie.Core;
using RPSZombie.Gestures;
using RPSZombie.Hands;
using RPSZombie.Items;
using RPSZombie.Vision;
using UnityEngine;

namespace RPSZombie.Rounds
{
    public sealed class RoundController : MonoBehaviour
    {
        [SerializeField] private ZombieHand playerHand;
        [SerializeField] private ZombieHand enemyHand;
        [SerializeField] private EnemyGestureBrain enemyBrain;
        [SerializeField] private CombatantBody playerBody;
        [SerializeField] private CombatantBody enemyBody;
        [SerializeField] private ItemInventory inventory;
        [SerializeField] private VisionController visionController;
        [SerializeField] private GameAudioBus audioBus;
        [SerializeField] private float revealSeconds = 1.2f;

        private readonly IGestureDetector gestureDetector = new GestureDetector();
        private readonly RpsRules rules = new RpsRules();
        private readonly RoundStateMachine stateMachine = new RoundStateMachine();

        private GestureEvaluation playerEvaluation;
        private GestureEvaluation enemyEvaluation;
        private bool enemyLocked;
        private Coroutine revealRoutine;

        public event Action<RoundPhase> PhaseChanged;
        public event Action<GestureEvaluation, GestureEvaluation> GesturesChanged;
        public event Action<RoundOutcome, string> RoundResolved;

        public RoundPhase Phase => stateMachine.Phase;
        public GestureEvaluation PlayerEvaluation => playerEvaluation;
        public GestureEvaluation EnemyEvaluation => enemyEvaluation;
        public bool CanUseItems => Phase == RoundPhase.Preparation;

        private void Awake()
        {
            stateMachine.PhaseChanged += phase => PhaseChanged?.Invoke(phase);
        }

        private void OnEnable()
        {
            if (playerHand != null)
            {
                playerHand.HandChanged += HandlePlayerHandChanged;
            }
        }

        private void OnDisable()
        {
            if (playerHand != null)
            {
                playerHand.HandChanged -= HandlePlayerHandChanged;
            }
        }

        private void Start()
        {
            BeginRound();
        }

        public void AdvanceFromUi()
        {
            switch (Phase)
            {
                case RoundPhase.Preparation:
                    TryLockAndReveal();
                    break;
                case RoundPhase.Resolution:
                    stateMachine.Force(RoundPhase.Reward);
                    inventory?.RefillConsumedSlots();
                    break;
                case RoundPhase.Reward:
                    BeginRound();
                    break;
            }
        }

        public void LockEnemyHandImmediately()
        {
            if (enemyLocked || enemyBrain == null)
            {
                return;
            }

            enemyBrain.ChooseAndPose();
            enemyEvaluation = gestureDetector.Evaluate(enemyHand.BuildSnapshot());
            enemyLocked = true;
            audioBus?.Play(AudioCue.GestureLock);
            GesturesChanged?.Invoke(playerEvaluation, enemyEvaluation);
        }

        private void BeginRound()
        {
            if (revealRoutine != null)
            {
                StopCoroutine(revealRoutine);
                revealRoutine = null;
            }

            playerBody?.DecayTemporaryRestores();
            enemyBody?.DecayTemporaryRestores();
            enemyLocked = false;
            visionController?.SetRoundReveal(false);
            playerEvaluation = gestureDetector.Evaluate(playerHand.BuildSnapshot());
            enemyEvaluation = new GestureEvaluation(GestureType.Invalid, "Enemy has not locked.");
            GesturesChanged?.Invoke(playerEvaluation, enemyEvaluation);
            RoundResolved?.Invoke(RoundOutcome.Draw, string.Empty);
            stateMachine.Force(RoundPhase.Preparation);
        }

        private void TryLockAndReveal()
        {
            playerEvaluation = gestureDetector.Evaluate(playerHand.BuildSnapshot());
            if (!playerEvaluation.IsValid)
            {
                RoundResolved?.Invoke(RoundOutcome.Invalid, playerEvaluation.Reason);
                GesturesChanged?.Invoke(playerEvaluation, enemyEvaluation);
                return;
            }

            LockEnemyHandImmediately();
            audioBus?.Play(AudioCue.GestureLock);
            stateMachine.Force(RoundPhase.Lock);
            stateMachine.Force(RoundPhase.Reveal);
            visionController?.SetRoundReveal(true);
            audioBus?.Play(AudioCue.RoundReveal);

            revealRoutine = StartCoroutine(ResolveAfterReveal());
        }

        private IEnumerator ResolveAfterReveal()
        {
            yield return new WaitForSeconds(revealSeconds);
            ResolveRound();
        }

        private void ResolveRound()
        {
            RoundOutcome outcome = rules.Resolve(playerEvaluation.Gesture, enemyEvaluation.Gesture);
            string message = BuildResultMessage(outcome);

            if (outcome == RoundOutcome.PlayerWin)
            {
                enemyBody?.Vitals?.Damage(1);
                audioBus?.Play(AudioCue.Win);
            }
            else if (outcome == RoundOutcome.EnemyWin || outcome == RoundOutcome.Invalid)
            {
                playerBody?.Vitals?.Damage(1);
                audioBus?.Play(AudioCue.Lose);
            }

            if (outcome == RoundOutcome.PlayerWin || outcome == RoundOutcome.EnemyWin || outcome == RoundOutcome.Invalid)
            {
                audioBus?.Play(AudioCue.OrganDamage);
            }

            stateMachine.Force(RoundPhase.Resolution);
            RoundResolved?.Invoke(outcome, message);
            GesturesChanged?.Invoke(playerEvaluation, enemyEvaluation);
        }

        private string BuildResultMessage(RoundOutcome outcome)
        {
            switch (outcome)
            {
                case RoundOutcome.PlayerWin:
                    return "You take an organ.";
                case RoundOutcome.EnemyWin:
                    return "The enemy takes an organ.";
                case RoundOutcome.Invalid:
                    return "Invalid gesture. The chair tightens.";
                default:
                    return "Stalemate.";
            }
        }

        private void HandlePlayerHandChanged(ZombieHand hand)
        {
            if (Phase != RoundPhase.Preparation)
            {
                return;
            }

            playerEvaluation = gestureDetector.Evaluate(playerHand.BuildSnapshot());
            GesturesChanged?.Invoke(playerEvaluation, enemyEvaluation);
        }

#if UNITY_EDITOR
        public void EditorConfigure(
            ZombieHand configuredPlayerHand,
            ZombieHand configuredEnemyHand,
            EnemyGestureBrain configuredEnemyBrain,
            CombatantBody configuredPlayerBody,
            CombatantBody configuredEnemyBody,
            ItemInventory configuredInventory,
            VisionController configuredVision,
            GameAudioBus configuredAudio)
        {
            playerHand = configuredPlayerHand;
            enemyHand = configuredEnemyHand;
            enemyBrain = configuredEnemyBrain;
            playerBody = configuredPlayerBody;
            enemyBody = configuredEnemyBody;
            inventory = configuredInventory;
            visionController = configuredVision;
            audioBus = configuredAudio;
        }
#endif
    }
}
