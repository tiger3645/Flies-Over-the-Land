using System;
using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.InputLayer
{
    public class InputReader : MonoBehaviour
    {
        [SerializeField] InputActionAsset inputActions;
        [SerializeField] string gameplayMapName = "Player";
        [SerializeField] string uiMapName = "UI";

        InputActionMap gameplayMap;
        InputActionMap uiMap;

        InputAction moveAction;
        InputAction jumpAction;
        InputAction attackAction;
        InputAction blockAction;
        InputAction rollAction;
        InputAction interactAction;
        InputAction openInventoryAction;
        InputAction openMapAction;
        InputAction quickSlot1Action;
        InputAction quickSlot2Action;
        InputAction quickSlot3Action;

        public Vector2 MoveAxis => moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        public bool BlockHeld => blockAction != null && blockAction.IsPressed();

        public event Action JumpPressed;
        public event Action AttackPressed;
        public event Action RollPressed;
        public event Action InteractPressed;
        public event Action OpenInventoryPressed;
        public event Action OpenMapPressed;
        public event Action<int> QuickSlotPressed;

        void Awake()
        {
            if (inputActions == null)
            {
                Debug.LogError($"{nameof(InputReader)}: InputActionAsset is not assigned.", this);
                return;
            }

            gameplayMap = inputActions.FindActionMap(gameplayMapName, throwIfNotFound: true);
            uiMap = inputActions.FindActionMap(uiMapName, throwIfNotFound: false);

            moveAction = gameplayMap.FindAction("Move", true);
            jumpAction = gameplayMap.FindAction("Jump", true);
            attackAction = gameplayMap.FindAction("Attack", true);
            blockAction = gameplayMap.FindAction("Block", true);
            rollAction = gameplayMap.FindAction("Roll", true);
            interactAction = gameplayMap.FindAction("Interact", true);
            openInventoryAction = gameplayMap.FindAction("OpenInventory", true);
            openMapAction = gameplayMap.FindAction("OpenMap", true);
            quickSlot1Action = gameplayMap.FindAction("QuickSlot1", true);
            quickSlot2Action = gameplayMap.FindAction("QuickSlot2", true);
            quickSlot3Action = gameplayMap.FindAction("QuickSlot3", true);

            ServiceLocator.Register(this);
        }

        void OnEnable()
        {
            if (gameplayMap == null) return;
            jumpAction.performed += OnJump;
            attackAction.performed += OnAttack;
            rollAction.performed += OnRoll;
            interactAction.performed += OnInteract;
            openInventoryAction.performed += OnOpenInventory;
            openMapAction.performed += OnOpenMap;
            quickSlot1Action.performed += OnQuickSlot1;
            quickSlot2Action.performed += OnQuickSlot2;
            quickSlot3Action.performed += OnQuickSlot3;
            SetGameplayMap();
        }

        void OnDisable()
        {
            if (gameplayMap == null) return;
            jumpAction.performed -= OnJump;
            attackAction.performed -= OnAttack;
            rollAction.performed -= OnRoll;
            interactAction.performed -= OnInteract;
            openInventoryAction.performed -= OnOpenInventory;
            openMapAction.performed -= OnOpenMap;
            quickSlot1Action.performed -= OnQuickSlot1;
            quickSlot2Action.performed -= OnQuickSlot2;
            quickSlot3Action.performed -= OnQuickSlot3;
            gameplayMap.Disable();
            uiMap?.Disable();
        }

        void OnDestroy()
        {
            if (ServiceLocator.Get<InputReader>() == this)
            {
                ServiceLocator.Unregister<InputReader>();
            }
        }

        public void SetGameplayMap()
        {
            uiMap?.Disable();
            gameplayMap?.Enable();
        }

        public void SetUiMap()
        {
            gameplayMap?.Disable();
            uiMap?.Enable();
        }

        void OnJump(InputAction.CallbackContext _) => JumpPressed?.Invoke();
        void OnAttack(InputAction.CallbackContext _) => AttackPressed?.Invoke();
        void OnRoll(InputAction.CallbackContext _) => RollPressed?.Invoke();
        void OnInteract(InputAction.CallbackContext _) => InteractPressed?.Invoke();
        void OnOpenInventory(InputAction.CallbackContext _) => OpenInventoryPressed?.Invoke();
        void OnOpenMap(InputAction.CallbackContext _) => OpenMapPressed?.Invoke();
        void OnQuickSlot1(InputAction.CallbackContext _) => QuickSlotPressed?.Invoke(1);
        void OnQuickSlot2(InputAction.CallbackContext _) => QuickSlotPressed?.Invoke(2);
        void OnQuickSlot3(InputAction.CallbackContext _) => QuickSlotPressed?.Invoke(3);
    }
}
