using UnityEngine;
using UnityEngine.UIElements;
using System.Collections;
using System.Collections.Generic;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class ShutterControllerConstants
    {
        public const int Motor1 = 1;
        public const int Motor2 = 2;
        public const int Motor3 = 3;
        public const int Motor4 = 4;

        public const int Port1MotorA = 0;
        public const int Port1MotorB = 1;
        public const int Port2MotorA = 0;
        public const int Port2MotorB = 1;

        public const float DirectionForward = 1f;
        public const float DirectionBackward = -1f;

        public const int PhaseStartForward = 0;
        public const int PhaseStartBackward = 3;

        public const int PhaseCount = 4;
        public const int PhaseIncrement = 1;

        public const int Zero = 0;

        public const string StopLog = "EMERGENCY STOP";

        public const float DefaultMmPerRevolution = 2.4f; 
    }

    public class ShutterController : MonoBehaviour, IShutterStateWriter
    {
        [SerializeField] private SubD15Port subDPort1;
        [SerializeField] private SubD15Port subDPort2;

        [SerializeField] private float mmPerRevolution = ShutterControllerConstants.DefaultMmPerRevolution;
        [SerializeField] private float stepsPerRevolution = 200f;

        [SerializeField] private float stepFrequency = 1000f;

        [SerializeField] private float minPositionMm = 0f;
        [SerializeField] private float maxPositionMm = 50f;

        [SerializeField] private string commandSource = "UnityUI";

        [SerializeField] private BeamScript beamDownstream;
        [SerializeField] private BeamScript[] beamComponents;
        [SerializeField] private Carriage[] carriageComponents;
        [SerializeField] private RotatingMechanism[] rotatingComponents;
        [SerializeField] private StepperMotor[] stepperComponents;

        [SerializeField] private UIDocument uiDocument;
        [SerializeField] private ShutterView shutterView;
        [SerializeField] private ExpandController[] expandControllers;
        [SerializeField] private EquipmentDataSourceBehaviour[] externalDataSources;

        private Coroutine moveM1, moveM2, moveM3, moveM4;
        private readonly List<IEquipmentDataSource> dataSources = new();
        private readonly ShutterStateModel stateModel = new();
        private readonly EquipmentStateAggregator aggregator = new();

        private float mmPerStep => mmPerRevolution / stepsPerRevolution;

        public float MmPerRevolution => mmPerRevolution;

        public void SetAcceleratedMode(bool accelerated)
        {
            float targetMm = accelerated
                ? CarriageConstants.AcceleratedMmPerRevolution
                : CarriageConstants.DefaultMmPerRevolution;

            if (Mathf.Approximately(mmPerRevolution, targetMm))
                return;

            mmPerRevolution = targetMm;
        }

        private void Start()
        {
            aggregator.AggregatedStateChanged += OnAggregatedStateChanged;
            aggregator.SystemSnapshotChanged += OnSystemSnapshotChanged;

            if (shutterView == null)
            {
                shutterView = GetComponent<ShutterView>();
                if (shutterView == null)
                {
                    shutterView = gameObject.AddComponent<ShutterView>();
                }
            }

            stateModel.InitializeAxis(ShutterControllerConstants.Motor1, minPositionMm, maxPositionMm);
            stateModel.InitializeAxis(ShutterControllerConstants.Motor2, minPositionMm, maxPositionMm);
            stateModel.InitializeAxis(ShutterControllerConstants.Motor3, minPositionMm, maxPositionMm);
            stateModel.InitializeAxis(ShutterControllerConstants.Motor4, minPositionMm, maxPositionMm);

            UnityUiEquipmentDataSource uiDataSource =
                new UnityUiEquipmentDataSource(uiDocument, shutterView, commandSource, expandControllers);

            RegisterDataSource(uiDataSource);

            if (externalDataSources != null)
            {
                foreach (var dataSource in externalDataSources)
                {
                    RegisterDataSource(dataSource);
                }
            }

            SubscribeComponentStates();
            PublishComponentState();
        }

        private void OnDestroy()
        {
            aggregator.AggregatedStateChanged -= OnAggregatedStateChanged;
            aggregator.SystemSnapshotChanged -= OnSystemSnapshotChanged;
            UnsubscribeComponentStates();
        }

        private void RegisterDataSource(IEquipmentDataSource dataSource)
        {
            if (dataSource == null) return;

            dataSources.Add(dataSource);
            dataSource.CommandRequested += OnCommandRequested;
        }

        private void OnCommandRequested(EquipmentCommandDto commandRequest)
        {
            if (commandRequest == null) return;

            if (!stateModel.TryCreateMoveCommand(
                commandRequest.motorId,
                commandRequest.targetPositionMm,
                commandRequest.source,
                out EquipmentCommandDto acceptedCommand,
                out string rejectionReason))
            {
                Debug.LogWarning($"Command rejected: {rejectionReason}");
                return;
            }

            ShutterAxisState axis = stateModel.GetAxisState(acceptedCommand.motorId);
            if (axis == null) return;

            float delta = acceptedCommand.targetPositionMm - axis.actualPositionMm;

            int steps = Mathf.RoundToInt(Mathf.Abs(delta) / mmPerStep);
            if (steps == 0) return;

            int direction = delta > 0 ? 1 : -1;
            int motorId = acceptedCommand.motorId;

            switch (motorId)
            {
                case ShutterControllerConstants.Motor1:
                    if (moveM1 != null) StopCoroutine(moveM1);
                    moveM1 = StartCoroutine(SendPhases(subDPort1, ShutterControllerConstants.Port1MotorA, steps, direction, motorId, acceptedCommand));
                    break;

                case ShutterControllerConstants.Motor2:
                    if (moveM2 != null) StopCoroutine(moveM2);
                    moveM2 = StartCoroutine(SendPhases(subDPort1, ShutterControllerConstants.Port1MotorB, steps, direction, motorId, acceptedCommand));
                    break;

                case ShutterControllerConstants.Motor3:
                    if (moveM3 != null) StopCoroutine(moveM3);
                    moveM3 = StartCoroutine(SendPhases(subDPort2, ShutterControllerConstants.Port2MotorA, steps, direction, motorId, acceptedCommand));
                    break;

                case ShutterControllerConstants.Motor4:
                    if (moveM4 != null) StopCoroutine(moveM4);
                    moveM4 = StartCoroutine(SendPhases(subDPort2, ShutterControllerConstants.Port2MotorB, steps, direction, motorId, acceptedCommand));
                    break;
            }
        }

        private IEnumerator SendPhases(SubD15Port port, int motorIndex, int totalSteps, int direction, int motorId, EquipmentCommandDto command)
        {
            float stepInterval = 1f / stepFrequency;

            int phase = direction > 0
                ? ShutterControllerConstants.PhaseStartForward
                : ShutterControllerConstants.PhaseStartBackward;

            int stepsDone = 0;

            stateModel.MarkMovementStarted(motorId);
            PublishComponentState();

            while (stepsDone < totalSteps)
            {
                port.SetMotorPhase(motorIndex, phase);

                yield return new WaitForSeconds(stepInterval);

                if (direction > 0)
                {
                    phase = (phase + ShutterControllerConstants.PhaseIncrement) % ShutterControllerConstants.PhaseCount;
                    if (phase == 0) stepsDone++;
                }
                else
                {
                    phase = (phase - ShutterControllerConstants.PhaseIncrement + ShutterControllerConstants.PhaseCount) % ShutterControllerConstants.PhaseCount;
                    if (phase == ShutterControllerConstants.PhaseStartBackward) stepsDone++;
                }
            }

            port.SetMotorPhase(motorIndex, ShutterControllerConstants.Zero);

            stateModel.MarkMovementCompleted(motorId);
            PublishComponentState();

            if (command != null)
            {
                command.result = EquipmentCommandResult.Completed;
                command.details = $"Movement completed. Motor {motorId}.";
            }
        }

        public void ApplyDelta(int motorId, float deltaMm)
        {
            stateModel.ApplyPositionDelta(motorId, deltaMm);
            PublishComponentState();
        }

        public void EmergencyStop()
        {
            if (moveM1 != null) StopCoroutine(moveM1);
            if (moveM2 != null) StopCoroutine(moveM2);
            if (moveM3 != null) StopCoroutine(moveM3);
            if (moveM4 != null) StopCoroutine(moveM4);

            subDPort1.SetMotorPhase(0, 0);
            subDPort1.SetMotorPhase(1, 0);
            subDPort2.SetMotorPhase(0, 0);
            subDPort2.SetMotorPhase(1, 0);

            stateModel.EmergencyStop();
            PublishComponentState();

            Debug.Log(ShutterControllerConstants.StopLog);
        }

        private void PublishComponentState()
        {
            var a1 = stateModel.GetAxisState(1);
            var a2 = stateModel.GetAxisState(2);
            var a3 = stateModel.GetAxisState(3);
            var a4 = stateModel.GetAxisState(4);

            ShutterStateSnapshotDto snapshot = new ShutterStateSnapshotDto
            {
                equipmentState = stateModel.equipmentState,
                positionState = stateModel.positionState,
                m1ActualPositionMm = a1 != null ? a1.actualPositionMm : 0f,
                m2ActualPositionMm = a2 != null ? a2.actualPositionMm : 0f,
                m3ActualPositionMm = a3 != null ? a3.actualPositionMm : 0f,
                m4ActualPositionMm = a4 != null ? a4.actualPositionMm : 0f,
                m1IsMoving = a1 != null && a1.isMoving,
                m2IsMoving = a2 != null && a2.isMoving,
                m3IsMoving = a3 != null && a3.isMoving,
                m4IsMoving = a4 != null && a4.isMoving
            };

            aggregator.UpdateShutterState(snapshot);
        }

        private void OnAggregatedStateChanged(ShutterStateSnapshotDto snapshot)
        {
            foreach (var source in dataSources)
            {
                source.PublishState(snapshot);
            }

            UpdateBeamFromSnapshot(snapshot);
        }

        private void UpdateBeamFromSnapshot(ShutterStateSnapshotDto snapshot)
        {
            if (beamDownstream == null || snapshot == null) return;

            beamDownstream.SetFromMotorStatesMm(
                snapshot.m1ActualPositionMm,
                snapshot.m2ActualPositionMm,
                snapshot.m3ActualPositionMm,
                snapshot.m4ActualPositionMm);
        }

        private void SubscribeComponentStates()
        {
            SubscribeSteppers(stepperComponents);
            SubscribeRotating(rotatingComponents);
            SubscribeCarriages(carriageComponents);
            SubscribeBeams(beamComponents);

            if (beamDownstream != null)
            {
                beamDownstream.OnStateChanged -= OnBeamStateChanged;
                beamDownstream.OnStateChanged += OnBeamStateChanged;
            }
        }

        private void UnsubscribeComponentStates()
        {
            UnsubscribeSteppers(stepperComponents);
            UnsubscribeRotating(rotatingComponents);
            UnsubscribeCarriages(carriageComponents);
            UnsubscribeBeams(beamComponents);

            if (beamDownstream != null)
            {
                beamDownstream.OnStateChanged -= OnBeamStateChanged;
            }
        }

        private void SubscribeSteppers(StepperMotor[] components)
        {
            if (components == null) return;

            foreach (var c in components)
            {
                if (c == null) continue;
                c.OnStateChanged -= OnStepperStateChanged;
                c.OnStateChanged += OnStepperStateChanged;
                OnStepperStateChanged(c.GetStateSnapshot());
            }
        }

        private void UnsubscribeSteppers(StepperMotor[] components)
        {
            if (components == null) return;

            foreach (var c in components)
            {
                if (c == null) continue;
                c.OnStateChanged -= OnStepperStateChanged;
            }
        }

        private void SubscribeRotating(RotatingMechanism[] components)
        {
            if (components == null) return;

            foreach (var c in components)
            {
                if (c == null) continue;
                c.OnStateChanged -= OnRotatingStateChanged;
                c.OnStateChanged += OnRotatingStateChanged;
            }
        }

        private void UnsubscribeRotating(RotatingMechanism[] components)
        {
            if (components == null) return;

            foreach (var c in components)
            {
                if (c == null) continue;
                c.OnStateChanged -= OnRotatingStateChanged;
            }
        }

        private void SubscribeCarriages(Carriage[] components)
        {
            if (components == null) return;

            foreach (var c in components)
            {
                if (c == null) continue;
                c.OnStateChanged -= OnCarriageStateChanged;
                c.OnStateChanged += OnCarriageStateChanged;
            }
        }

        private void UnsubscribeCarriages(Carriage[] components)
        {
            if (components == null) return;

            foreach (var c in components)
            {
                if (c == null) continue;
                c.OnStateChanged -= OnCarriageStateChanged;
            }
        }

        private void SubscribeBeams(BeamScript[] components)
        {
            if (components == null) return;

            foreach (var c in components)
            {
                if (c == null) continue;
                c.OnStateChanged -= OnBeamStateChanged;
                c.OnStateChanged += OnBeamStateChanged;
            }
        }

        private void UnsubscribeBeams(BeamScript[] components)
        {
            if (components == null) return;

            foreach (var c in components)
            {
                if (c == null) continue;
                c.OnStateChanged -= OnBeamStateChanged;
            }
        }

        private void OnStepperStateChanged(StepperMotorStateDto snapshot) => aggregator.UpdateStepperState(snapshot);
        private void OnRotatingStateChanged(RotatingMechanismStateDto snapshot) => aggregator.UpdateRotatingMechanismState(snapshot);
        private void OnCarriageStateChanged(CarriageStateDto snapshot) => aggregator.UpdateCarriageState(snapshot);
        private void OnBeamStateChanged(BeamComponentStateDto snapshot) => aggregator.UpdateBeamState(snapshot);

        private void OnSystemSnapshotChanged(EquipmentSystemSnapshotDto snapshot) { }
    }
}