import uuid
import json
import time
import random
import logging
import csv
import os
from kafka import KafkaProducer
from datetime import datetime, timedelta

logging.basicConfig(level=logging.INFO)
logger = logging.getLogger(__name__)

# Kafka Connect's JDBC sink needs the schema inside every JSON message
# (value.converter.schemas.enable=true), so each field is declared with its Connect type.
MESSAGE_SCHEMA = [
    ("ShuttleID", "string"), ("LocationID", "string"), ("TemperatureC", "double"),
    ("MotorStatus", "string"), ("AlarmStatus", "string"), ("BatteryLevel", "int32"),
    ("BatteryHealth", "int32"), ("LoadWeightKG", "double"), ("LoadType", "string"),
    ("ShuttleSpeed", "double"), ("ShuttleDirection", "string"), ("MotorTemperatureC", "double"),
    ("DoorStatus", "string"), ("EmergencyStopActivated", "string"), ("LastMaintenanceDate", "string"),
    ("LastPositionUpdate", "string"), ("CommunicationStatus", "string"),
    ("CommunicationSignalStrength", "int32"), ("FirmwareVersion", "string"), ("OperatingMode", "string"),
    ("HoursSinceLastMaintenance", "int32"), ("TotalOperationalHours", "int32"),
    ("TemperatureWarningLevel", "int32"), ("ShuttleStatus", "string"),
    ("ErrorCode", "string"), ("ErrorDescription", "string"),
]
_CONVERTERS = {"string": str, "double": float, "int32": int}


def to_connect_envelope(message):
    """Wrap a flat message in the {schema, payload} envelope expected by Kafka Connect."""
    payload = {}
    for name, field_type in MESSAGE_SCHEMA:
        value = message.get(name)
        payload[name] = None if value is None else _CONVERTERS[field_type](value)
    return {
        "schema": {
            "type": "struct",
            "name": "EquipmentStatus",
            "optional": False,
            "fields": [{"type": t, "optional": True, "field": n} for n, t in MESSAGE_SCHEMA],
        },
        "payload": payload,
    }


class OrderSimulator:
    def __init__(self, kafka_broker=None, topic='EquipmentStatus_topic', csv_file='equipment_status.csv'):
        self.kafka_broker = kafka_broker or os.getenv('KAFKA_BROKER', 'localhost:9092')
        self.topic = topic
        self.csv_file = csv_file
        self.producer = None
        self.csv_headers = [
            "ShuttleID", "LocationID", "TemperatureC", "MotorStatus", "AlarmStatus",
            "BatteryLevel", "BatteryHealth", "LoadWeightKG", "LoadType", "ShuttleSpeed",
            "ShuttleDirection", "MotorTemperatureC", "DoorStatus", "EmergencyStopActivated",
            "LastMaintenanceDate", "LastPositionUpdate", "CommunicationStatus",
            "CommunicationSignalStrength", "FirmwareVersion", "OperatingMode",
            "HoursSinceLastMaintenance", "TotalOperationalHours", "TemperatureWarningLevel",
            "ShuttleStatus", "ErrorCode", "ErrorDescription"
        ]
        self.init_csv()
        self.init_kafka()

    def init_kafka(self):
        """Create the Kafka producer; the simulator keeps writing the CSV if Kafka is unreachable"""
        try:
            self.producer = KafkaProducer(
                bootstrap_servers=self.kafka_broker,
                key_serializer=lambda k: k.encode('utf-8'),
                value_serializer=lambda v: json.dumps(v).encode('utf-8'),
                acks='all',
                retries=3,
            )
            logger.info(f"Connected to Kafka broker {self.kafka_broker}, topic {self.topic}")
        except Exception as e:
            self.producer = None
            logger.error(f"Kafka unavailable at {self.kafka_broker}; messages will only go to CSV: {e}")

    def send_to_kafka(self, message):
        """Publish the message to Kafka, keyed by shuttle so each shuttle stays ordered"""
        if self.producer is None:
            return
        try:
            self.producer.send(self.topic, key=message["ShuttleID"], value=to_connect_envelope(message))
        except Exception as e:
            logger.error(f"Failed to send message to Kafka: {e}")

    def init_csv(self):
        """Initialize CSV file with headers if it doesn't exist"""
        if not os.path.exists(self.csv_file):
            try:
                with open(self.csv_file, 'w', newline='', encoding='utf-8') as f:
                    writer = csv.DictWriter(f, fieldnames=self.csv_headers)
                    writer.writeheader()
                logger.info(f"Created CSV file: {self.csv_file}")
            except Exception as e:
                logger.error(f"Failed to create CSV file: {e}")
                raise
        else:
            logger.info(f"CSV file already exists: {self.csv_file}")

    def generate_Equipment(self, LastMaintenanceStartDate_range: datetime, LastMaintenanceEndDate_range: datetime):
        """
        Generate a random equipment/shuttle status event within a maintenance datetime range
        """
        # Define location IDs and shuttle IDs
        location_ids = ["LOC-A-01", "LOC-A-04", "LOC-B-03", "LOC-B-05", "LOC-C-02", "LOC-C-07", "LOC-D-02", "LOC-D-07"]
        shuttle_ids = ["SHUTTLE-001", "SHUTTLE-002", "SHUTTLE-003", "SHUTTLE-004", "SHUTTLE-005", "SHUTTLE-006", "SHUTTLE-007", "SHUTTLE-008"]
        
        # Select random shuttle
        shuttle_index = random.randint(0, len(shuttle_ids) - 1)
        shuttle_id = shuttle_ids[shuttle_index]
        location_id = location_ids[shuttle_index]
        
        # Generate random last maintenance date within range
        last_maintenance_date = LastMaintenanceStartDate_range + (LastMaintenanceEndDate_range - LastMaintenanceStartDate_range) * random.random()
        
        # Generate last position update (recent, within last hour)
        last_position_update = datetime.now() - timedelta(minutes=random.randint(1, 60))
        
        # Generate status and related fields
        status_choices = ["Moving", "Idle", "Loading", "Unloading", "Error"]
        status = random.choice(status_choices)
        
        # Determine motor status based on shuttle status
        if status == "Moving":
            motor_status = "Running"
            shuttle_speed = round(random.uniform(0.5, 2.0), 1)
            shuttle_direction = random.choice(["Forward", "Reverse"])
        elif status in ["Loading", "Unloading"]:
            motor_status = "Running"
            shuttle_speed = round(random.uniform(0.1, 0.8), 1)
            shuttle_direction = "Stopped"
        elif status == "Error":
            motor_status = random.choice(["Fault", "Stopped"])
            shuttle_speed = 0
            shuttle_direction = "Stopped"
        else:  # Idle
            motor_status = "Stopped"
            shuttle_speed = 0
            shuttle_direction = "Stopped"
        
        # Temperature and motor temperature
        base_temp = random.uniform(19, 26)
        temperature_c = round(base_temp, 1)
        motor_temperature_c = round(base_temp + random.uniform(15, 50), 1)
        
        # Battery and health (degraded if lots of operational hours)
        total_operational_hours = random.randint(900, 4200)
        battery_level = random.randint(35, 98) if status != "Error" else random.randint(25, 50)
        battery_health = max(40, 100 - (total_operational_hours // 500))
        
        # Load information
        load_types = ["Pallet", "Box", "Tote", "None"]
        load_type = load_types[0] if status in ["Moving", "Loading", "Unloading"] else "None"
        load_weight_kg = random.randint(50, 250) if load_type != "None" else 0
        
        # Door status
        door_status = "Open" if status == "Error" else "Closed"
        
        # Emergency stop
        emergency_stop = "TRUE" if status == "Error" else "FALSE"
        
        # Alarm and communication status
        if status == "Error":
            alarm_status = "Critical"
            communication_status = random.choice(["Online", "Offline"])
        elif battery_level < 50:
            alarm_status = "Warning"
            communication_status = "Online"
        else:
            alarm_status = "None"
            communication_status = "Online"
        
        communication_signal_strength = random.randint(40, 92) if communication_status == "Online" else random.randint(20, 45)
        
        # Firmware version
        firmware_versions = ["v1.1.8", "v1.1.9", "v1.2.1", "v1.2.3", "v1.2.4"]
        firmware_version = random.choice(firmware_versions)
        
        # Operating mode
        operating_mode = "Automatic" if shuttle_id not in ["SHUTTLE-002", "SHUTTLE-006", "SHUTTLE-008"] else "Manual"
        
        # Hours since last maintenance
        hours_since_last_maintenance = int((datetime.now() - last_maintenance_date).total_seconds() / 3600)
        
        # Temperature warning level
        temperature_warning_level = 65 if shuttle_id in ["SHUTTLE-001", "SHUTTLE-004", "SHUTTLE-005"] else 60
        
        # Error code and description
        error_code = None
        error_description = None
        if status == "Error":
            error_choices = [
                ("E102", "Motor Overheat"),
                ("E215", "Communication Failure"),
                ("E301", "Battery Critical"),
                ("E405", "Door Malfunction"),
                ("E500", "System Shutdown")
            ]
            error_code, error_description = random.choice(error_choices)
        
        message = {
            "ShuttleID": shuttle_id,
            "LocationID": location_id,
            "TemperatureC": temperature_c,
            "MotorStatus": motor_status,
            "AlarmStatus": alarm_status,
            "BatteryLevel": battery_level,
            "BatteryHealth": battery_health,
            "LoadWeightKG": load_weight_kg,
            "LoadType": load_type,
            "ShuttleSpeed": shuttle_speed,
            "ShuttleDirection": shuttle_direction,
            "MotorTemperatureC": motor_temperature_c,
            "DoorStatus": door_status,
            "EmergencyStopActivated": emergency_stop,
            "LastMaintenanceDate": last_maintenance_date.strftime("%m/%d/%Y"),
            "LastPositionUpdate": last_position_update.isoformat(),
            "CommunicationStatus": communication_status,
            "CommunicationSignalStrength": communication_signal_strength,
            "FirmwareVersion": firmware_version,
            "OperatingMode": operating_mode,
            "HoursSinceLastMaintenance": hours_since_last_maintenance,
            "TotalOperationalHours": total_operational_hours,
            "TemperatureWarningLevel": temperature_warning_level,
            "ShuttleStatus": status,
            "ErrorCode": error_code,
            "ErrorDescription": error_description
        }

        return message

    def write_to_csv(self, message):
        """Write equipment status message to CSV file"""
        try:
            with open(self.csv_file, 'a', newline='', encoding='utf-8') as f:
                writer = csv.DictWriter(f, fieldnames=self.csv_headers)
                writer.writerow(message)
            logger.info(f"Message written to CSV: {self.csv_file}")
        except Exception as e:
            logger.error(f"Failed to write to CSV file: {e}")

    def run(self, LastMaintenanceStartDate_range, LastMaintenanceEndDate_range, interval=4):
        logger.info(f"Starting equipment simulator (interval: {interval}s)")
        try:
            while True:
                message = self.generate_Equipment(LastMaintenanceStartDate_range, LastMaintenanceEndDate_range)
                # Write to CSV before sending to Kafka
                self.write_to_csv(message)
                self.send_to_kafka(message)
                logger.info(f"Sent equipment status: {message}")
                time.sleep(interval)
        except KeyboardInterrupt:
            logger.info("Simulator stopped by user")
        except Exception as e:
            logger.error(f"Error in simulation: {e}")
        finally:
            if self.producer is not None:
                self.producer.flush()
                self.producer.close()


if __name__ == '__main__':
    simulator = OrderSimulator()
    simulator.run(
            LastMaintenanceStartDate_range=datetime(2026, 11, 1, 8, 0),
            LastMaintenanceEndDate_range=datetime(2026, 11, 30, 8, 0),
            interval=0
    )
