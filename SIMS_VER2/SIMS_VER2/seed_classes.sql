-- =============================================
-- Seed Classes Data
-- Run this script to add sample classes with courses and students
-- =============================================

USE SIMS_DB2;
GO

-- Check if classes already exist
IF EXISTS (SELECT 1 FROM Classes)
BEGIN
    PRINT 'Classes already exist. Skipping seed data.';
    RETURN;
END
GO

-- Get Faculty IDs
DECLARE @Faculty1Id int = (SELECT Id FROM Users WHERE Username = 'faculty1');
DECLARE @Faculty2Id int = (SELECT Id FROM Users WHERE Username = 'faculty2');

-- Get Course IDs
DECLARE @CS101Id int = (SELECT Id FROM Courses WHERE CourseCode = 'CS101');
DECLARE @CS201Id int = (SELECT Id FROM Courses WHERE CourseCode = 'CS201');
DECLARE @CS301Id int = (SELECT Id FROM Courses WHERE CourseCode = 'CS301');
DECLARE @IT101Id int = (SELECT Id FROM Courses WHERE CourseCode = 'IT101');
DECLARE @CS401Id int = (SELECT Id FROM Courses WHERE CourseCode = 'CS401');

-- Get Student IDs
DECLARE @JohnDoeId int = (SELECT Id FROM Students WHERE StudentCode = 'BD00001');
DECLARE @JaneSmithId int = (SELECT Id FROM Students WHERE StudentCode = 'BD00002');
DECLARE @BobJohnsonId int = (SELECT Id FROM Students WHERE StudentCode = 'BD00003');
DECLARE @AliceWilliamsId int = (SELECT Id FROM Students WHERE StudentCode = 'BD00004');
DECLARE @CharlieBrownId int = (SELECT Id FROM Students WHERE StudentCode = 'BD00005');

-- Insert Classes
INSERT INTO [Classes] ([ClassCode], [ClassName], [Semester], [Year], [Program], [InstructorUserId], [MaxStudents], [Status], [Description])
VALUES
('CS2024-01', 'Computer Science Class 2024 - Batch 01', 'Fall', 2024, 'Computer Science', @Faculty1Id, 30, 'OPEN', 'Main class for Computer Science students enrolled in Fall 2024'),
('IT2024-01', 'Information Technology Class 2024 - Batch 01', 'Fall', 2024, 'Information Technology', @Faculty2Id, 35, 'OPEN', 'Main class for IT students enrolled in Fall 2024'),
('CS2025-01', 'Computer Science Class 2025 - Batch 01', 'Spring', 2025, 'Computer Science', @Faculty1Id, 25, 'OPEN', 'Main class for Computer Science students enrolled in Spring 2025');
GO

-- Get Class IDs
DECLARE @CS2024_01Id int = (SELECT Id FROM Classes WHERE ClassCode = 'CS2024-01');
DECLARE @IT2024_01Id int = (SELECT Id FROM Classes WHERE ClassCode = 'IT2024-01');
DECLARE @CS2025_01Id int = (SELECT Id FROM Classes WHERE ClassCode = 'CS2025-01');

-- Assign Courses to Classes (ClassCourse)
INSERT INTO [ClassCourses] ([ClassId], [CourseId], [InstructorUserId], [Status])
VALUES
-- CS2024-01 has CS101, CS201, CS301
(@CS2024_01Id, @CS101Id, @Faculty1Id, 'ACTIVE'),
(@CS2024_01Id, @CS201Id, @Faculty1Id, 'ACTIVE'),
(@CS2024_01Id, @CS301Id, @Faculty2Id, 'ACTIVE'),
-- IT2024-01 has IT101
(@IT2024_01Id, @IT101Id, @Faculty2Id, 'ACTIVE'),
-- CS2025-01 has CS401
(@CS2025_01Id, @CS401Id, @Faculty1Id, 'ACTIVE');
GO

-- Enroll Students to Classes (ClassEnrollment)
INSERT INTO [ClassEnrollments] ([ClassId], [StudentId], [Status], [EnrollmentDate])
VALUES
-- CS2024-01 enrollments
(@CS2024_01Id, @JohnDoeId, 'ENROLLED', GETDATE()),
(@CS2024_01Id, @JaneSmithId, 'ENROLLED', GETDATE()),
(@CS2024_01Id, @CharlieBrownId, 'ENROLLED', GETDATE()),
-- IT2024-01 enrollments
(@IT2024_01Id, @BobJohnsonId, 'ENROLLED', GETDATE()),
(@IT2024_01Id, @AliceWilliamsId, 'ENROLLED', GETDATE());
GO

PRINT 'Classes, ClassCourses, and ClassEnrollments have been seeded successfully!';
GO

