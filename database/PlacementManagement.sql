/* =====================================================================
   Placement Management System - SQL Server schema + seed data
   Re-runnable REBUILD script: drops and recreates all application tables.
   Do NOT run against a database that holds data you want to keep.
   Run with SSMS, Azure Data Studio, or:  sqlcmd -S <server> -i PlacementManagement.sql
   ===================================================================== */
IF DB_ID(N'PlacementManagementDB') IS NULL
    CREATE DATABASE PlacementManagementDB;
GO
USE PlacementManagementDB;
GO

/* ---------- Drop (child -> parent) ---------- */
IF OBJECT_ID(N'dbo.Feedback', N'U') IS NOT NULL DROP TABLE dbo.Feedback;
IF OBJECT_ID(N'dbo.PlacementRecords', N'U') IS NOT NULL DROP TABLE dbo.PlacementRecords;
IF OBJECT_ID(N'dbo.ApplicationHistory', N'U') IS NOT NULL DROP TABLE dbo.ApplicationHistory;
IF OBJECT_ID(N'dbo.Applications', N'U') IS NOT NULL DROP TABLE dbo.Applications;
IF OBJECT_ID(N'dbo.Drives', N'U') IS NOT NULL DROP TABLE dbo.Drives;
IF OBJECT_ID(N'dbo.Companies', N'U') IS NOT NULL DROP TABLE dbo.Companies;
IF OBJECT_ID(N'dbo.Students', N'U') IS NOT NULL DROP TABLE dbo.Students;
IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL DROP TABLE dbo.Users;
IF OBJECT_ID(N'dbo.Roles', N'U') IS NOT NULL DROP TABLE dbo.Roles;
GO

/* ---------- Tables ---------- */
CREATE TABLE dbo.Roles (
    RoleId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
    Name    NVARCHAR(30) NOT NULL CONSTRAINT UQ_Roles_Name UNIQUE
);

CREATE TABLE dbo.Users (
    UserId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    Email         NVARCHAR(256) NOT NULL CONSTRAINT UQ_Users_Email UNIQUE,
    PasswordHash  NVARCHAR(400) NOT NULL,
    FullName      NVARCHAR(120) NOT NULL,
    RoleId        INT NOT NULL CONSTRAINT FK_Users_Roles REFERENCES dbo.Roles(RoleId),
    IsActive      BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,
    CreatedAt     DATETIME2(0) NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSDATETIME(),
    FailedLogins  INT NOT NULL CONSTRAINT DF_Users_FailedLogins DEFAULT 0,
    LockoutEnd    DATETIME2(0) NULL
);
CREATE INDEX IX_Users_RoleId ON dbo.Users(RoleId);

CREATE TABLE dbo.Students (
    StudentId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Students PRIMARY KEY,
    UserId           INT NOT NULL CONSTRAINT UQ_Students_UserId UNIQUE
                         CONSTRAINT FK_Students_Users REFERENCES dbo.Users(UserId),
    RollNumber       NVARCHAR(30) NOT NULL CONSTRAINT UQ_Students_Roll UNIQUE,
    Branch           NVARCHAR(20) NOT NULL,
    GraduationYear   INT NOT NULL,
    Cgpa             DECIMAL(4,2) NOT NULL CONSTRAINT CK_Students_Cgpa CHECK (Cgpa BETWEEN 0 AND 10),
    Phone            NVARCHAR(20) NULL,
    Skills           NVARCHAR(500) NULL,
    ResumeReference  NVARCHAR(300) NULL,
    UpdatedAt        DATETIME2(0) NOT NULL CONSTRAINT DF_Students_UpdatedAt DEFAULT SYSDATETIME()
);
CREATE INDEX IX_Students_Branch_Cgpa ON dbo.Students(Branch, Cgpa);

CREATE TABLE dbo.Companies (
    CompanyId    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Companies PRIMARY KEY,
    Name         NVARCHAR(150) NOT NULL CONSTRAINT UQ_Companies_Name UNIQUE,
    Industry     NVARCHAR(100) NULL,
    Website      NVARCHAR(200) NULL,
    Description  NVARCHAR(1500) NULL,
    IsActive     BIT NOT NULL CONSTRAINT DF_Companies_IsActive DEFAULT 1,
    CreatedAt    DATETIME2(0) NOT NULL CONSTRAINT DF_Companies_CreatedAt DEFAULT SYSDATETIME()
);

CREATE TABLE dbo.Drives (
    DriveId              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Drives PRIMARY KEY,
    CompanyId            INT NOT NULL CONSTRAINT FK_Drives_Companies REFERENCES dbo.Companies(CompanyId),
    RoleTitle            NVARCHAR(150) NOT NULL,
    Description          NVARCHAR(2000) NULL,
    Location             NVARCHAR(150) NULL,
    PackageLpa           DECIMAL(8,2) NULL,
    MinCgpa              DECIMAL(4,2) NOT NULL CONSTRAINT CK_Drives_MinCgpa CHECK (MinCgpa BETWEEN 0 AND 10),
    EligibleBranches     NVARCHAR(100) NOT NULL CONSTRAINT DF_Drives_Branches DEFAULT N'ALL',  -- 'ALL' or comma list e.g. 'CSE,IT'
    GraduationYear       INT NOT NULL,
    DriveDate            DATETIME2(0) NOT NULL,
    ApplicationDeadline  DATETIME2(0) NOT NULL,
    IsOpen               BIT NOT NULL CONSTRAINT DF_Drives_IsOpen DEFAULT 1,
    IsActive             BIT NOT NULL CONSTRAINT DF_Drives_IsActive DEFAULT 1,
    CreatedBy            INT NOT NULL CONSTRAINT FK_Drives_Users REFERENCES dbo.Users(UserId),
    CreatedAt            DATETIME2(0) NOT NULL CONSTRAINT DF_Drives_CreatedAt DEFAULT SYSDATETIME(),
    CONSTRAINT CK_Drives_Deadline CHECK (ApplicationDeadline <= DriveDate)
);
CREATE INDEX IX_Drives_Company ON dbo.Drives(CompanyId);
CREATE INDEX IX_Drives_Listing ON dbo.Drives(IsActive, IsOpen, DriveDate) INCLUDE (ApplicationDeadline, MinCgpa, GraduationYear);

CREATE TABLE dbo.Applications (
    ApplicationId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Applications PRIMARY KEY,
    DriveId        INT NOT NULL CONSTRAINT FK_Applications_Drives REFERENCES dbo.Drives(DriveId),
    StudentId      INT NOT NULL CONSTRAINT FK_Applications_Students REFERENCES dbo.Students(StudentId),
    Status         NVARCHAR(20) NOT NULL CONSTRAINT DF_Applications_Status DEFAULT N'Applied'
                       CONSTRAINT CK_Applications_Status CHECK (Status IN (N'Applied', N'Shortlisted', N'Selected', N'Rejected', N'Withdrawn')),
    AppliedAt      DATETIME2(0) NOT NULL CONSTRAINT DF_Applications_AppliedAt DEFAULT SYSDATETIME(),
    UpdatedAt      DATETIME2(0) NOT NULL CONSTRAINT DF_Applications_UpdatedAt DEFAULT SYSDATETIME(),
    CoverNote      NVARCHAR(500) NULL,
    CONSTRAINT UQ_Applications_Drive_Student UNIQUE (DriveId, StudentId)
);
CREATE INDEX IX_Applications_Student ON dbo.Applications(StudentId, AppliedAt DESC);
CREATE INDEX IX_Applications_Drive_Status ON dbo.Applications(DriveId, Status);
CREATE INDEX IX_Applications_Status ON dbo.Applications(Status, AppliedAt DESC);

CREATE TABLE dbo.ApplicationHistory (          -- status audit trail (append-only)
    HistoryId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ApplicationHistory PRIMARY KEY,
    ApplicationId    INT NOT NULL CONSTRAINT FK_History_Applications REFERENCES dbo.Applications(ApplicationId),
    OldStatus        NVARCHAR(20) NULL,
    NewStatus        NVARCHAR(20) NOT NULL,
    ChangedByUserId  INT NOT NULL CONSTRAINT FK_History_Users REFERENCES dbo.Users(UserId),
    ChangedAt        DATETIME2(0) NOT NULL CONSTRAINT DF_History_ChangedAt DEFAULT SYSDATETIME(),
    Note             NVARCHAR(300) NULL
);
CREATE INDEX IX_History_Application ON dbo.ApplicationHistory(ApplicationId, ChangedAt);

CREATE TABLE dbo.PlacementRecords (
    PlacementId    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PlacementRecords PRIMARY KEY,
    ApplicationId  INT NOT NULL CONSTRAINT UQ_Placement_Application UNIQUE
                       CONSTRAINT FK_Placement_Applications REFERENCES dbo.Applications(ApplicationId),
    Outcome        NVARCHAR(20) NOT NULL CONSTRAINT CK_Placement_Outcome CHECK (Outcome IN (N'Selected', N'Rejected')),
    PackageLpa     DECIMAL(8,2) NULL,
    JoiningDate    DATETIME2(0) NULL,
    Remarks        NVARCHAR(500) NULL,
    RecordedBy     INT NOT NULL CONSTRAINT FK_Placement_Users REFERENCES dbo.Users(UserId),
    RecordedAt     DATETIME2(0) NOT NULL CONSTRAINT DF_Placement_RecordedAt DEFAULT SYSDATETIME()
);
CREATE INDEX IX_Placement_Outcome ON dbo.PlacementRecords(Outcome, RecordedAt DESC);

CREATE TABLE dbo.Feedback (
    FeedbackId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Feedback PRIMARY KEY,
    CompanyId       INT NOT NULL CONSTRAINT FK_Feedback_Companies REFERENCES dbo.Companies(CompanyId),
    DriveId         INT NOT NULL CONSTRAINT FK_Feedback_Drives REFERENCES dbo.Drives(DriveId),
    StudentId       INT NOT NULL CONSTRAINT FK_Feedback_Students REFERENCES dbo.Students(StudentId),
    Rating          INT NOT NULL CONSTRAINT CK_Feedback_Rating CHECK (Rating BETWEEN 1 AND 5),
    Review          NVARCHAR(1000) NOT NULL,
    Status          NVARCHAR(20) NOT NULL CONSTRAINT DF_Feedback_Status DEFAULT N'Pending'
                        CONSTRAINT CK_Feedback_Status CHECK (Status IN (N'Pending', N'Approved', N'Rejected')),
    CreatedAt       DATETIME2(0) NOT NULL CONSTRAINT DF_Feedback_CreatedAt DEFAULT SYSDATETIME(),
    ModeratedBy     INT NULL CONSTRAINT FK_Feedback_Moderator REFERENCES dbo.Users(UserId),
    ModeratedAt     DATETIME2(0) NULL,
    ModerationNote  NVARCHAR(300) NULL,
    CONSTRAINT UQ_Feedback_Drive_Student UNIQUE (DriveId, StudentId)
);
CREATE INDEX IX_Feedback_Company_Status ON dbo.Feedback(CompanyId, Status, CreatedAt DESC);
CREATE INDEX IX_Feedback_Status ON dbo.Feedback(Status, CreatedAt DESC);
GO

/* ---------- Seed data (single batch; dates are relative to the day the script runs) ---------- */
SET NOCOUNT ON;
DECLARE @Today DATETIME2(0) = CAST(CAST(SYSDATETIME() AS DATE) AS DATETIME2(0));

INSERT INTO dbo.Roles (Name) VALUES (N'Admin'), (N'PlacementOfficer'), (N'Student');

/* Users: admin@placement.local / Admin@123; officers / Officer@123; students / Student@123 */
INSERT INTO dbo.Users (Email, PasswordHash, FullName, RoleId) VALUES
  (N'admin@placement.local', N'PBKDF2$100000$jw2MFEADo931PPHPg5dtBg==$C/NCrk0+64G6U6vdhMP30n6LsK58zcuQSfRDBu1YCBw=', N'Asha Verma', 1),
  (N'officer1@placement.local', N'PBKDF2$100000$Fiw+ru7T+PFv9LC9NWrEaw==$edrjVggFjGoAWtdWHQ40s5SffLkDtvgN8HQQl3qxiiQ=', N'Priya Raman', 2),
  (N'officer2@placement.local', N'PBKDF2$100000$ftB5xRAT4fihFEeNreWuyg==$icVpXgDRc4jZ6gAmIrBIqAhWGfBgdSRmiJb9Pf8hUww=', N'Karthik Subramanian', 2),
  (N'student1@student.local', N'PBKDF2$100000$sq6DneWf3EAoDl39xatx6A==$EWGg5n1+U94FMzJ1RNqNMy6X/1LL2kKn9KgXb4WfioU=', N'Aarav Mehta', 3),
  (N'student2@student.local', N'PBKDF2$100000$xJnypaeAhyOzoVTWY44vlg==$7xepudktQbRFUQ0O9zezEHPcaUt95aGZ0u/nnoJVa/E=', N'Diya Nair', 3),
  (N'student3@student.local', N'PBKDF2$100000$RHAco9MS3FYku1/jBBlwhQ==$e6nVZ7j506FWpAug50T9FeM530D+4K3Gv3JyIwU/ZzE=', N'Rohan Iyer', 3),
  (N'student4@student.local', N'PBKDF2$100000$XJvVia18zR20HFmI3z+mOw==$8UT8CNoddFhsDY6rgO6e04lhn3rNeO/aJbeIITI65Ek=', N'Sneha Kulkarni', 3),
  (N'student5@student.local', N'PBKDF2$100000$HkrN5q5aiL8WV+fPGwinmg==$Yz2ip9JtM67XQW1j/HwuNpQGLdgAAXSSJ+LxY1dB4xw=', N'Vikram Rao', 3),
  (N'student6@student.local', N'PBKDF2$100000$HRTknAiNRHrQ/5wd9B77lQ==$SLNWIOqZCO+xbkpqmsxLUMFdXJqWx5GDMCyM0D18R4I=', N'Ananya Das', 3),
  (N'student7@student.local', N'PBKDF2$100000$tKbTZmR3LfxBjOllavcP3g==$FsesFNYMIBQ/HsIJA0fS4M1vT7tEBa5j0FiInZeTQRY=', N'Imran Sheikh', 3),
  (N'student8@student.local', N'PBKDF2$100000$wlTo7CzM8Of7X/q3kGR79A==$M+xwlw1c6l4I//AC5QUOHN4SwP13WeD4b12B2P+xyGA=', N'Meera Pillai', 3);

INSERT INTO dbo.Students (UserId, RollNumber, Branch, GraduationYear, Cgpa, Phone, Skills, ResumeReference) VALUES
  (4,  N'23CSE001',  N'CSE',  2027, 8.90, N'9840000001', N'C#, SQL, ASP.NET Core, Azure',        N'https://resumes.example.edu/23cse001.pdf'),
  (5,  N'23CSE014',  N'CSE',  2027, 9.20, N'9840000002', N'Java, Spring Boot, Microservices',    N'https://resumes.example.edu/23cse014.pdf'),
  (6,  N'23IT007',   N'IT',   2027, 7.80, N'9840000003', N'Python, Django, PostgreSQL',          N'https://resumes.example.edu/23it007.pdf'),
  (7,  N'23ECE011',  N'ECE',  2027, 8.10, N'9840000004', N'Embedded C, VHDL, MATLAB',            NULL),
  (8,  N'23MECH005', N'MECH', 2027, 6.90, N'9840000005', N'AutoCAD, SolidWorks',                 NULL),
  (9,  N'23CSE022',  N'CSE',  2027, 7.20, N'9840000006', N'JavaScript, React, Node.js',          N'https://resumes.example.edu/23cse022.pdf'),
  (10, N'23EEE003',  N'EEE',  2027, 8.40, N'9840000007', N'PLC, Power Systems, Python',          NULL),
  (11, N'24CSE031',  N'CSE',  2028, 8.60, N'9840000008', N'C++, DSA, SQL',                       NULL);

INSERT INTO dbo.Companies (Name, Industry, Website, Description) VALUES
  (N'Nimbus Cloud Systems',    N'Cloud & SaaS',        N'https://nimbus.example.com',   N'Enterprise cloud platform provider with teams across product engineering and support.'),
  (N'Orion Analytics',         N'Data & Analytics',    N'https://orion.example.com',    N'Analytics consultancy building BI and ML solutions for retail and banking clients.'),
  (N'Vertex Manufacturing',    N'Manufacturing',       N'https://vertex.example.com',   N'Industrial equipment manufacturer with plants in Chennai and Pune.'),
  (N'Helix Pharma Tech',       N'Pharma / Life sciences', N'https://helix.example.com', N'Pharmaceutical technology firm focused on quality and process engineering.'),
  (N'BlueLeaf Fintech',        N'Financial technology', N'https://blueleaf.example.com', N'Payments and lending platform serving over 5 million users.'),
  (N'Quantum Circuits Ltd',    N'Electronics',         N'https://quantum.example.com',  N'Embedded systems and IoT hardware company.');

INSERT INTO dbo.Drives (CompanyId, RoleTitle, Description, Location, PackageLpa, MinCgpa, EligibleBranches, GraduationYear, DriveDate, ApplicationDeadline, IsOpen, IsActive, CreatedBy) VALUES
  (1, N'Software Engineer',          N'Build and operate cloud services using C# and .NET. Includes an online assessment, two technical rounds and an HR round.', N'Chennai', 12.00, 7.50, N'CSE,IT',         2027, DATEADD(HOUR,10,DATEADD(DAY,20,@Today)),  DATEADD(HOUR,17,DATEADD(DAY,14,@Today)),  1, 1, 2),
  (2, N'Data Analyst',               N'SQL, Power BI and statistics. Case-study based selection.',                                                               N'Bengaluru', 8.50, 7.00, N'CSE,IT,ECE,EEE', 2027, DATEADD(HOUR,10,DATEADD(DAY,25,@Today)),  DATEADD(HOUR,17,DATEADD(DAY,18,@Today)),  1, 1, 2),
  (3, N'Graduate Engineer Trainee',  N'Shop-floor rotation program across production, quality and maintenance.',                                                 N'Pune',      5.50, 6.00, N'MECH,EEE',      2027, DATEADD(HOUR,9, DATEADD(DAY,15,@Today)),  DATEADD(HOUR,17,DATEADD(DAY,10,@Today)),  1, 1, 2),
  (5, N'Backend Developer',          N'High-throughput payment services. Strong DSA and SQL expected.',                                                          N'Mumbai',   14.00, 8.00, N'CSE,IT',         2027, DATEADD(HOUR,10,DATEADD(DAY,30,@Today)),  DATEADD(HOUR,17,DATEADD(DAY,21,@Today)),  1, 1, 3),
  (6, N'Embedded Engineer',          N'Firmware for IoT devices in C/C++.',                                                                                      N'Hyderabad', 9.00, 7.50, N'ECE,EEE',        2027, DATEADD(HOUR,10,DATEADD(DAY,18,@Today)),  DATEADD(HOUR,17,DATEADD(DAY,12,@Today)),  1, 1, 3),
  (4, N'Quality Analyst',            N'Quality assurance for pharma manufacturing systems.',                                                                     N'Chennai',   4.80, 6.50, N'ALL',            2027, DATEADD(HOUR,10,DATEADD(DAY,-20,@Today)), DATEADD(HOUR,17,DATEADD(DAY,-30,@Today)), 0, 1, 3),
  (1, N'Cloud Support Associate',    N'Customer-facing technical support for cloud workloads.',                                                                  N'Chennai',   7.00, 7.00, N'ALL',            2027, DATEADD(HOUR,10,DATEADD(DAY,-45,@Today)), DATEADD(HOUR,17,DATEADD(DAY,-55,@Today)), 0, 1, 2),
  (2, N'Business Analyst (2028 batch)', N'Early-hiring drive for the 2028 batch.',                                                                               N'Bengaluru', 6.50, 7.00, N'ALL',            2028, DATEADD(HOUR,10,DATEADD(DAY,40,@Today)),  DATEADD(HOUR,17,DATEADD(DAY,30,@Today)),  1, 1, 2),
  (3, N'Design Engineer',            N'Withdrawn requirement - deactivated example.',                                                                            N'Pune',      6.00, 7.00, N'MECH',           2027, DATEADD(HOUR,10,DATEADD(DAY,22,@Today)),  DATEADD(HOUR,17,DATEADD(DAY,15,@Today)),  0, 0, 2);

INSERT INTO dbo.Applications (DriveId, StudentId, Status, AppliedAt, UpdatedAt, CoverNote) VALUES
  (7, 1, N'Selected',    DATEADD(DAY,-60,@Today), DATEADD(DAY,-48,@Today), N'Keen on cloud engineering.'),   -- 1
  (7, 2, N'Selected',    DATEADD(DAY,-60,@Today), DATEADD(DAY,-48,@Today), NULL),                             -- 2
  (7, 3, N'Rejected',    DATEADD(DAY,-59,@Today), DATEADD(DAY,-50,@Today), NULL),                             -- 3
  (6, 5, N'Selected',    DATEADD(DAY,-35,@Today), DATEADD(DAY,-22,@Today), NULL),                             -- 4
  (6, 6, N'Rejected',    DATEADD(DAY,-34,@Today), DATEADD(DAY,-25,@Today), NULL),                             -- 5
  (1, 1, N'Applied',     DATEADD(DAY,-3,@Today),  DATEADD(DAY,-3,@Today),  N'Experienced with .NET.'),         -- 6
  (1, 2, N'Shortlisted', DATEADD(DAY,-4,@Today),  DATEADD(DAY,-1,@Today),  NULL),                             -- 7
  (2, 1, N'Applied',     DATEADD(DAY,-2,@Today),  DATEADD(DAY,-2,@Today),  NULL),                             -- 8
  (2, 3, N'Applied',     DATEADD(DAY,-2,@Today),  DATEADD(DAY,-2,@Today),  NULL),                             -- 9
  (2, 4, N'Withdrawn',   DATEADD(DAY,-5,@Today),  DATEADD(DAY,-3,@Today),  NULL),                             -- 10
  (3, 5, N'Applied',     DATEADD(DAY,-1,@Today),  DATEADD(DAY,-1,@Today),  NULL),                             -- 11
  (5, 4, N'Applied',     DATEADD(DAY,-2,@Today),  DATEADD(DAY,-2,@Today),  NULL),                             -- 12
  (5, 7, N'Shortlisted', DATEADD(DAY,-3,@Today),  DATEADD(DAY,-1,@Today),  NULL),                             -- 13
  (4, 2, N'Applied',     DATEADD(DAY,-1,@Today),  DATEADD(DAY,-1,@Today),  NULL);                             -- 14

/* Audit trail (student user ids: student n -> UserId n+3; officer1 = 2, officer2 = 3) */
INSERT INTO dbo.ApplicationHistory (ApplicationId, OldStatus, NewStatus, ChangedByUserId, ChangedAt, Note) VALUES
  (1,  NULL, N'Applied',     4, DATEADD(DAY,-60,@Today), N'Application submitted'),
  (1,  N'Applied', N'Shortlisted', 2, DATEADD(DAY,-52,@Today), N'Cleared online assessment'),
  (1,  N'Shortlisted', N'Selected', 2, DATEADD(DAY,-48,@Today), N'Outcome recorded in placement record'),
  (2,  NULL, N'Applied',     5, DATEADD(DAY,-60,@Today), N'Application submitted'),
  (2,  N'Applied', N'Shortlisted', 2, DATEADD(DAY,-52,@Today), NULL),
  (2,  N'Shortlisted', N'Selected', 2, DATEADD(DAY,-48,@Today), N'Outcome recorded in placement record'),
  (3,  NULL, N'Applied',     6, DATEADD(DAY,-59,@Today), N'Application submitted'),
  (3,  N'Applied', N'Rejected', 2, DATEADD(DAY,-50,@Today), N'Outcome recorded in placement record'),
  (4,  NULL, N'Applied',     8, DATEADD(DAY,-35,@Today), N'Application submitted'),
  (4,  N'Applied', N'Shortlisted', 3, DATEADD(DAY,-28,@Today), NULL),
  (4,  N'Shortlisted', N'Selected', 3, DATEADD(DAY,-22,@Today), N'Outcome recorded in placement record'),
  (5,  NULL, N'Applied',     9, DATEADD(DAY,-34,@Today), N'Application submitted'),
  (5,  N'Applied', N'Rejected', 3, DATEADD(DAY,-25,@Today), N'Outcome recorded in placement record'),
  (6,  NULL, N'Applied',     4, DATEADD(DAY,-3,@Today),  N'Application submitted'),
  (7,  NULL, N'Applied',     5, DATEADD(DAY,-4,@Today),  N'Application submitted'),
  (7,  N'Applied', N'Shortlisted', 2, DATEADD(DAY,-1,@Today), N'Profile matches the role'),
  (8,  NULL, N'Applied',     4, DATEADD(DAY,-2,@Today),  N'Application submitted'),
  (9,  NULL, N'Applied',     6, DATEADD(DAY,-2,@Today),  N'Application submitted'),
  (10, NULL, N'Applied',     7, DATEADD(DAY,-5,@Today),  N'Application submitted'),
  (10, N'Applied', N'Withdrawn', 7, DATEADD(DAY,-3,@Today), N'Withdrawn by student'),
  (11, NULL, N'Applied',     8, DATEADD(DAY,-1,@Today),  N'Application submitted'),
  (12, NULL, N'Applied',     7, DATEADD(DAY,-2,@Today),  N'Application submitted'),
  (13, NULL, N'Applied',    10, DATEADD(DAY,-3,@Today),  N'Application submitted'),
  (13, N'Applied', N'Shortlisted', 3, DATEADD(DAY,-1,@Today), NULL),
  (14, NULL, N'Applied',     5, DATEADD(DAY,-1,@Today),  N'Application submitted');

INSERT INTO dbo.PlacementRecords (ApplicationId, Outcome, PackageLpa, JoiningDate, Remarks, RecordedBy, RecordedAt) VALUES
  (1, N'Selected', 7.00, DATEADD(DAY,120,@Today), N'Offer accepted.',                   2, DATEADD(DAY,-48,@Today)),
  (2, N'Selected', 7.50, DATEADD(DAY,120,@Today), N'Offer accepted; relocating.',       2, DATEADD(DAY,-48,@Today)),
  (3, N'Rejected', NULL, NULL,                    N'Did not clear the technical round.', 2, DATEADD(DAY,-50,@Today)),
  (4, N'Selected', 4.80, DATEADD(DAY,90,@Today),  N'Offer accepted.',                   3, DATEADD(DAY,-22,@Today)),
  (5, N'Rejected', NULL, NULL,                    N'Aptitude score below cut-off.',      3, DATEADD(DAY,-25,@Today));

INSERT INTO dbo.Feedback (CompanyId, DriveId, StudentId, Rating, Review, Status, CreatedAt, ModeratedBy, ModeratedAt, ModerationNote) VALUES
  (1, 7, 1, 5, N'Well organised process; interviewers were friendly and feedback was prompt.', N'Approved', DATEADD(DAY,-40,@Today), 1, DATEADD(DAY,-39,@Today), NULL),
  (1, 7, 2, 4, N'Good technical round. Wish the HR round had been scheduled earlier.',        N'Approved', DATEADD(DAY,-40,@Today), 1, DATEADD(DAY,-39,@Today), NULL),
  (1, 7, 3, 2, N'Process was slow and communication was poor.',                                N'Pending',  DATEADD(DAY,-30,@Today), NULL, NULL, NULL),
  (4, 6, 5, 4, N'Straightforward aptitude test and a fair interview.',                         N'Approved', DATEADD(DAY,-15,@Today), 1, DATEADD(DAY,-14,@Today), NULL);
GO
