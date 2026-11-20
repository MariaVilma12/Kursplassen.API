CREATE DATABASE IF NOT EXISTS kursplassen
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;

USE kursplassen;

CREATE TABLE users (
    id CHAR(36) NOT NULL,
    email VARCHAR(254) NOT NULL,
    password_hash VARCHAR(255) NOT NULL,
    display_name VARCHAR(120) NOT NULL,
    role ENUM('Participant', 'Instructor') NOT NULL,
    created_at_utc DATETIME(6) NOT NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uq_users_email (email)
) ENGINE=InnoDB;

CREATE TABLE courses (
    id CHAR(36) NOT NULL,
    owner_user_id CHAR(36) NOT NULL,
    title VARCHAR(180) NOT NULL,
    description TEXT NOT NULL,
    starts_at_utc DATETIME(6) NOT NULL,
    ends_at_utc DATETIME(6) NOT NULL,
    location VARCHAR(180) NOT NULL,
    capacity INT UNSIGNED NOT NULL,
    status ENUM('draft', 'published', 'cancelled') NOT NULL,
    created_at_utc DATETIME(6) NOT NULL,
    updated_at_utc DATETIME(6) NOT NULL,
    PRIMARY KEY (id),
    KEY ix_courses_owner_user_id (owner_user_id),
    CONSTRAINT fk_courses_owner_user
        FOREIGN KEY (owner_user_id) REFERENCES users (id)
) ENGINE=InnoDB;

CREATE TABLE registrations (
    id CHAR(36) NOT NULL,
    course_id CHAR(36) NOT NULL,
    participants_user_id CHAR(36) NOT NULL,
    registered_at_utc DATETIME(6) NOT NULL,
    cancelled_at_utc DATETIME(6) NULL,
    active_participant_user_id CHAR(36) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uq_registrations_active_participant (course_id, active_participant_user_id),
    KEY ix_registrations_course_cancelled (course_id, cancelled_at_utc),
    KEY ix_registrations_participant_user_id (participants_user_id),
    CONSTRAINT fk_registrations_course
        FOREIGN KEY (course_id) REFERENCES courses (id),
    CONSTRAINT fk_registrations_participant_user
        FOREIGN KEY (participants_user_id) REFERENCES users (id),
    CONSTRAINT fk_registrations_active_participant_user
        FOREIGN KEY (active_participant_user_id) REFERENCES users (id)
) ENGINE=InnoDB;
