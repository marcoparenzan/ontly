from generated.route import (
    DurationMeasure,
    LengthMeasure,
    Route,
    SpeedMeasure,
    TemperatureMeasure,
    WeatherReading,
)


def main() -> None:
    distance = LengthMeasure.from_unit(3.0, "Mile")
    duration = DurationMeasure.from_unit(900.0, "Second")
    speed = SpeedMeasure.from_unit(60.0, "MilePerHour")
    route = Route(distance=distance, duration=duration, average_speed=speed)

    print(f"Distance: {route.distance.in_unit('Kilometre'):.3f} km")
    print(f"Distance: {route.distance.in_unit('Mile'):.3f} mi")
    print(f"Average speed: {route.average_speed.in_unit('MetrePerSecond'):.3f} m/s")

    weather = WeatherReading(
        temperature=TemperatureMeasure.from_unit(68.0, "Fahrenheit")
    )
    print(f"Temperature: {weather.temperature.in_unit('Celsius'):.1f} °C")
    print(f"Temperature: {weather.temperature.in_unit('Kelvin'):.2f} K")


if __name__ == "__main__":
    main()
