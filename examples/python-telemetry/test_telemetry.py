import inspect
from dataclasses import FrozenInstanceError
from datetime import datetime, timezone

import pytest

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
    TelemetryIngestService,
    TemperatureMeasure,
    VibrationMeasure,
    WorkCenterCode,
)

NOW = EventTimestamp(datetime(2026, 8, 24, tzinfo=timezone.utc))


# ---- scalars enforce their constraints ------------------------------------

def test_work_center_code_rejects_blank_value():
    with pytest.raises(ValueError):
        WorkCenterCode("")


def test_work_center_code_rejects_value_over_max_length():
    with pytest.raises(ValueError):
        WorkCenterCode("X" * 21)


def test_efficiency_ratio_accepts_the_closed_interval_bounds():
    assert EfficiencyRatio(0.0).value == 0.0
    assert EfficiencyRatio(1.0).value == 1.0


@pytest.mark.parametrize("value", [-0.01, 1.01, 5.0])
def test_efficiency_ratio_rejects_values_outside_zero_to_one(value):
    with pytest.raises(ValueError):
        EfficiencyRatio(value)


def test_production_quantity_rejects_negative_values():
    from generated.telemetry import ProductionQuantity
    with pytest.raises(ValueError):
        ProductionQuantity(-1)


# ---- quantities carry their dimension, not just a float --------------------

def test_temperature_measure_round_trips_through_a_non_canonical_unit():
    reading = TemperatureMeasure.from_unit(70.0, "Celsius")

    assert reading.value == pytest.approx(343.15)          # stored canonically, in kelvin
    assert reading.in_unit("Celsius") == pytest.approx(70.0)
    assert reading.in_unit("Kelvin") == pytest.approx(343.15)


def test_temperature_measure_rejects_a_unit_from_another_dimension():
    reading = TemperatureMeasure.from_unit(20.0, "Celsius")

    with pytest.raises(ValueError):
        reading.in_unit("Second")  # Second belongs to the Time dimension


def test_line_speed_measure_uses_its_canonical_unit_directly():
    # LineSpeedMeasure has no offset unit besides its canonical MetrePerMinute,
    # so the plain constructor already holds a canonical value.
    speed = LineSpeedMeasure(46.2)

    assert speed.in_unit("MetrePerMinute") == pytest.approx(46.2)


# ---- generated records are frozen, matching the domain-first contract ------

def test_equipment_status_telemetry_is_immutable():
    status = EquipmentStatusTelemetry(
        work_center=WorkCenterCode("CELL-01"),
        state=MachineState("Running"),
        temperature=TemperatureMeasure.from_unit(65.0, "Celsius"),
        line_speed=LineSpeedMeasure(45.0),
        recorded_at=NOW,
    )

    with pytest.raises(FrozenInstanceError):
        status.state = MachineState("Stopped")  # type: ignore[misc]


# ---- a small KPI computed the same way the MES sample computes OEE --------

def test_oee_is_the_product_of_availability_performance_and_quality():
    performance = PerformanceTelemetry(
        work_center=WorkCenterCode("CELL-01"),
        availability=EfficiencyRatio(0.92),
        performance=EfficiencyRatio(0.88),
        quality=EfficiencyRatio(0.97),
        recorded_at=NOW,
    )

    oee = performance.availability.value * performance.performance.value * performance.quality.value

    assert oee == pytest.approx(0.92 * 0.88 * 0.97)
    assert oee == pytest.approx(0.785312)


def test_equipment_alarm_telemetry_carries_a_dimensioned_vibration_reading():
    alarm = EquipmentAlarmTelemetry(
        work_center=WorkCenterCode("CELL-02"),
        code=AlarmCode("VIB-201"),
        severity=AlarmSeverity("Warning"),
        message=AlarmMessage("Vibration above baseline."),
        vibration=VibrationMeasure(4.8),
        raised_at=NOW,
    )

    assert alarm.vibration.in_unit("MetrePerSecondSquared") == pytest.approx(4.8)


# ---- the generated interface has the shape the contract declared ----------

def test_telemetry_ingest_service_exposes_the_declared_operations():
    assert hasattr(TelemetryIngestService, "report_status")
    assert hasattr(TelemetryIngestService, "raise_alarm")
    assert inspect.iscoroutinefunction(TelemetryIngestService.report_status)
    assert inspect.iscoroutinefunction(TelemetryIngestService.raise_alarm)

    signature = inspect.signature(TelemetryIngestService.report_status)
    assert list(signature.parameters) == ["self", "input"]
    assert signature.return_annotation == "EquipmentStatusTelemetry"
