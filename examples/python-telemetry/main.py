from datetime import datetime, timezone

from generated.telemetry import (
    AlarmCode,
    AlarmMessage,
    AlarmSeverity,
    EfficiencyRatio,
    EquipmentAlarmTelemetry,
    EquipmentStatusTelemetry,
    EventTimestamp,
    LineSpeedMeasure,
    MachineState,
    PerformanceTelemetry,
    TemperatureMeasure,
    VibrationMeasure,
    WorkCenterCode,
)


def main() -> None:
    now = EventTimestamp(datetime.now(timezone.utc))

    status = EquipmentStatusTelemetry(
        work_center=WorkCenterCode("CELL-01"),
        state=MachineState("Running"),
        temperature=TemperatureMeasure.from_unit(68.5, "Celsius"),
        line_speed=LineSpeedMeasure(46.2),
        recorded_at=now,
    )
    print(
        f"{status.work_center.value}: {status.temperature.in_unit('Celsius'):.1f} °C "
        f"({status.temperature.in_unit('Kelvin'):.2f} K), {status.line_speed.value:.1f} m/min"
    )

    alarm = EquipmentAlarmTelemetry(
        work_center=WorkCenterCode("CELL-02"),
        code=AlarmCode("VIB-201"),
        severity=AlarmSeverity("Warning"),
        message=AlarmMessage("Vibration above baseline on spindle bearing."),
        vibration=VibrationMeasure(4.8),
        raised_at=now,
    )
    print(f"Alarm {alarm.code.value} on {alarm.work_center.value}: {alarm.message.value}")

    performance = PerformanceTelemetry(
        work_center=WorkCenterCode("CELL-01"),
        availability=EfficiencyRatio(0.92),
        performance=EfficiencyRatio(0.88),
        quality=EfficiencyRatio(0.97),
        recorded_at=now,
    )
    oee = performance.availability.value * performance.performance.value * performance.quality.value
    print(f"OEE for {performance.work_center.value}: {oee:.1%}")

    try:
        EfficiencyRatio(1.5)
    except ValueError as error:
        print(f"Rejected out-of-range efficiency ratio: {error}")


if __name__ == "__main__":
    main()
