-- The data used during the first development of InstaLike: Gotham City and its citizens.
-- Upload the pictures first (upload-sample-pictures.ps1): the rows reference them by their blob names.
-- Rows that already exist are skipped.

SET NOCOUNT ON
SET XACT_ABORT ON
SET QUOTED_IDENTIFIER ON

BEGIN TRANSACTION

DECLARE @SampleMember TABLE ([ID] uniqueidentifier, [SampleID] int PRIMARY KEY, [Nickname] varchar(20), [Password] varchar(64), [Name] varchar(30), [Surname] varchar(50), [Email] varchar(50), [Biography] varchar(500), [RegistrationDate] datetimeoffset(7), [ProfilePictureGuid] uniqueidentifier)
INSERT INTO @SampleMember VALUES
	('0780bc4b-e542-d873-47a0-0168cc98d4d4', 1, N'alby', N'qaj+aF606L5PF1XZUHJM85V3LuK+zJeIzVT5Nc/BxIxXBOlAX73HCL47+e31getE', N'Alberto', N'Dallagiacoma', N'alby@gotham.com', N'Stréordinério!', '2019-02-08T11:13:14.5809801+01:00', '19323a28-8a2b-e911-a7e3-58fb840515da'),
	('3149efb2-2f0b-5bca-7a8e-01692fc86b5b', 2, N'batman', N'EMyuO/+ixJ6Sk9dQizJEgehFId+SyVlccSJzwbhWLSm0oh4ScVXszNkmHwGa7s7H', N'Bruce', N'Wayne', N'batman@gotham.com', N'The Dark Knight!', '2019-02-27T17:27:37.6910298+01:00', '85e5f397-ac3a-e911-a7eb-58fb840515da'),
	('99fbea2e-10ed-7a2b-0349-01692fc963b1', 3, N'joker', N'6WSXAbyK+gd+604JpadErocB1SW1665/6pGjNZRRdR8ZohkQpwWn/Gi5Mm7k3RRs', N'Jack', N'Napier', N'joker@gotham.com', N'Smile, and your life will smile you as well!', '2019-02-27T17:28:41.2652968+01:00', '85a0b4bd-ac3a-e911-a7eb-58fb840515da'),
	('ebd46c2a-3c09-7ce9-54cd-016a35b370d5', 1003, N'catwoman', N'GAYQD0jRG3pOSA2vaiF2XJDAHIhyXV8Xq0BGOtmSa2xZ5sF2O/O6sAoU3zJZ5aI2', N'Selina', N'Kyle', N'selina@gotham.com', N'Say "Meow!" seven times.', '2019-04-19T15:05:13.4292010+02:00', '990279c4-a362-e911-a809-58fb840515da'),
	('595d7ab3-6581-2df1-92a4-016d3aa075e0', 1007, N'riddler', N'MeFOQnwf/hKmFHVNHBsPjvGQHjgWPQqf8Yei7s/E/sfwMPv8Ir1bRKS68ij6jclq', N'Edward', N'Nygma', N'riddler@gotham.com', N'Guess who!', '2019-09-16T17:10:57.5046807+02:00', '6f05cb95-f093-4f12-84ce-66d6dc8a40b1'),
	('7b1f0159-20df-9aad-f081-016f7266a0f6', 1008, N'penguin', N'FmVVKqP1r4JxTPyN1JKBkLBhiWsVAWyiS3P7Bijb7JbUvte/ghZQGN8MKToSasKX', N'Oswald', N'Cobblepot', N'mayor@gotham.com', N'A penguin is a bird that cannot fly! I am a man.', '2020-01-04T22:12:06.1342688+01:00', NULL),
	('fb95183b-d5a6-8a9a-98eb-01a270462921', 20001, N'twoface', N'X4WrRdnyFft1KvQ4B0djKJv+6Kr9L0EfivF2GZV8eLkif26B4hGJmZj+muGsfLpu', N'Harvey', N'Dent', N'harvey@gotham.com', N'Let the coin spin!', '2026-12-13T16:39:35.9691647+00:00', '0803d6ca-20a4-4c1d-9285-2a7033c67fca')

INSERT INTO [dbo].[Member] ([ID], [Nickname], [Name], [Surname], [Biography], [RegistrationDate], [ProfilePictureGuid])
SELECT s.[ID], s.[Nickname], s.[Name], s.[Surname], s.[Biography], s.[RegistrationDate], s.[ProfilePictureGuid]
FROM @SampleMember s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[Member] u WHERE u.[Nickname] = s.[Nickname])
ORDER BY s.[SampleID]

DECLARE @MemberID TABLE ([SampleID] int PRIMARY KEY, [ID] uniqueidentifier)
INSERT INTO @MemberID
SELECT s.[SampleID], u.[ID] FROM @SampleMember s INNER JOIN [dbo].[Member] u ON u.[Nickname] = s.[Nickname]

INSERT INTO [dbo].[Account] ([ID], [Username], [Password], [Email], [SecurityStamp], [FailedLogInAttempts], [LockedOutUntil])
SELECT u.[ID], s.[Nickname], s.[Password], s.[Email], NEWID(), 0, NULL
FROM @SampleMember s
	INNER JOIN @MemberID u ON u.[SampleID] = s.[SampleID]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[Account] a WHERE a.[ID] = u.[ID] OR a.[Username] = s.[Nickname] OR a.[Email] = s.[Email])
ORDER BY s.[SampleID]

DECLARE @SamplePost TABLE ([ID] uniqueidentifier, [SampleID] int PRIMARY KEY, [SampleMemberID] int, [Text] varchar(500), [PostDate] datetimeoffset(7), [PostGuid] uniqueidentifier)
INSERT INTO @SamplePost VALUES
	('498b88fe-408f-7cbf-30a1-01691552c8dc', 1, 1, N'Foggy street', '2019-02-22T14:09:00.7640603+01:00', 'c7ab5008-a336-e911-a7eb-58fb840515da'),
	('05eabce7-35d9-4c1f-ea8f-016938b73bac', 2, 2, N'Typical night on the Gotham''s roof. @joker #vigilante', '2019-03-01T11:05:26.3168209+01:00', '66c69388-093c-e911-a7ec-58fb840515da'),
	('a9696782-c60f-e80e-fb9d-016a35b6d26c', 1003, 1003, N'Myself! #girl #hot', '2019-04-19T15:08:55.0202857+02:00', '499f7148-a462-e911-a809-58fb840515da'),
	('503907ca-dfad-be46-9db3-0170a79ee8a3', 1004, 1, N'Vrooom! Vrooom! #tachometer #tripcomputer #bmw', '2020-03-04T23:16:14.2431950+01:00', 'fffd7969-75cd-44a5-d970-08d7c089a714'),
	('324289a5-25a6-79b6-e148-01692697c720', 10001, 1, N'My beloved C64. My first #computer, when I was 12.', '2019-02-25T22:37:54.9768428+01:00', '19ecd79b-4539-e911-9368-5cf370843de4'),
	('6d3f9fdd-97af-c3d2-a506-01692bea054c', 10003, 3, N'Booom!', '2019-02-26T23:25:50.9242782+01:00', '3d835c78-153a-e911-9369-5cf370843de4'),
	('b3662528-20b4-237a-d175-016940c28314', 10004, 2, N'Batmobile Roundup @alby', '2019-03-03T00:34:43.2200041+01:00', '9c7724c1-433d-e911-9371-5cf370843de4'),
	('cfe87767-309a-c687-1557-016a317f3741', 10005, 1, N'Masters! #guitar #bass #livemusic', '2019-04-18T19:29:41.9538994+02:00', '887e5f8c-ff61-e911-93b6-5cf370843de4'),
	('6bab11f4-6ea6-8e43-8933-01a2703ed43c', 20001, 1007, N'RiddlerSignal! #riddler #signal', '2026-12-13T16:31:35.4845250+00:00', '56a26582-9106-4811-97b6-628e79cbf849'),
	('7883ab15-cffa-8ea7-8805-01a2704b6bf0', 20002, 20001, N'With my dear friend @riddler!', '2026-12-13T16:45:20.7529143+00:00', '5f5fd366-ee83-494a-9c83-f8bbb443a4a4'),
	('780a34b2-3361-8ff0-998b-01a27051f6d3', 20003, 20001, N'The #coin was a 100-year celebration of the "Lady Gotham" statue.', '2026-12-13T16:52:29.5232946+00:00', '77dc86f9-b284-4b81-96f3-4d8d56ae37de')

INSERT INTO [dbo].[Post] ([ID], [MemberID], [Text], [PostDate], [PostGuid])
SELECT s.[ID], u.[ID], s.[Text], s.[PostDate], s.[PostGuid]
FROM @SamplePost s
	INNER JOIN @MemberID u ON u.[SampleID] = s.[SampleMemberID]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[Post] p WHERE p.[PostGuid] = s.[PostGuid])
ORDER BY s.[SampleID]

DECLARE @PostID TABLE ([SampleID] int PRIMARY KEY, [ID] uniqueidentifier)
INSERT INTO @PostID
SELECT s.[SampleID], p.[ID] FROM @SamplePost s INNER JOIN [dbo].[Post] p ON p.[PostGuid] = s.[PostGuid]

INSERT INTO [dbo].[Comment] ([ID], [Text], [MemberID], [PostID], [CommentDate])
SELECT s.[ID], s.[Text], u.[ID], p.[ID], s.[CommentDate]
FROM (VALUES
	('17a53ef8-4320-13ad-b888-016947cf4092', 4, N'I feel safe now! #gothamcitizen', 1, 2, '2019-03-04T09:25:58.6743344+01:00'),
	('15e658a4-5843-4184-9dca-01694968f94f', 5, N'Good place where to put a bomb!', 3, 1, '2019-03-04T16:53:30.1914165+01:00'),
	('4703bfe7-b018-5241-4331-016949763c1f', 7, N'If you try, I''ll stop you!', 2, 1, '2019-03-04T17:07:59.2631514+01:00'),
	('1949fb86-26ed-fe9a-efb3-0169fd6f177f', 1004, N'Anyway, a great view of the city! #gotham', 1, 2, '2019-04-08T16:51:50.0155919+02:00'),
	('83d8c1cf-fe68-2351-bb99-0169fd766712', 1005, N'Safe?? The best has yet to come! :-) #fool', 3, 2, '2019-04-08T16:59:49.1386881+02:00'),
	('290e4acc-db54-21cc-1cbb-0169fd806702', 1006, N'@batman, do you need a #Robin?', 1, 2, '2019-04-08T17:10:44.4828749+02:00'),
	('98a08b00-a4e5-b704-668f-016926b9852f', 10001, N'It was very cool!', 1, 10001, '2019-02-25T23:14:46.3198471+01:00'),
	('7106c515-8811-17d2-75ad-016926c3ebc7', 10006, N'I played many fantastic games with it!', 1, 10001, '2019-02-25T23:26:07.9435602+01:00'),
	('9dff6fc6-7e32-9180-4bd4-01692bedcd40', 10007, N'I will find you!', 2, 10003, '2019-02-26T23:29:58.7209252+01:00'),
	('04b494bd-768b-f237-5aae-016942bbb7e3', 10012, N'Number 2, My favourite! @joker', 1, 10004, '2019-03-03T09:46:32.4191183+01:00'),
	('2188cf73-5bb6-40a2-a11f-b51f0110c835', 20001, N'I''m going to turn it off, @riddler! #signal', 2, 20001, '2026-12-13T16:33:10.1404635+00:00'),
	('1dc41eee-b9b1-4e9d-930a-b51f011466be', 20002, N'...Having fun! @twoface', 1007, 20002, '2026-12-13T16:46:20.7883585+00:00'),
	('ce1d18c5-8586-43e4-96f5-b51f01151ccb', 20003, N'I think there are too many villains around! #crowded', 3, 20002, '2026-12-13T16:48:56.1391239+00:00')
) s ([ID], [SampleID], [Text], [SampleMemberID], [SamplePostID], [CommentDate])
	INNER JOIN @MemberID u ON u.[SampleID] = s.[SampleMemberID]
	INNER JOIN @PostID p ON p.[SampleID] = s.[SamplePostID]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[Comment] c WHERE c.[MemberID] = u.[ID] AND c.[PostID] = p.[ID] AND c.[CommentDate] = s.[CommentDate])
ORDER BY s.[SampleID]

INSERT INTO [dbo].[Follower] ([ID])
SELECT DISTINCT follower.[ID]
FROM (VALUES
	(1),
	(2),
	(3),
	(1007),
	(20001)
) s ([SampleFollowerID])
	INNER JOIN @MemberID follower ON follower.[SampleID] = s.[SampleFollowerID]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[Follower] f WHERE f.[ID] = follower.[ID])

INSERT INTO [dbo].[Follow] ([ID], [FollowerID], [FollowedID], [FollowDate])
SELECT s.[ID], follower.[ID], followed.[ID], s.[FollowDate]
FROM (VALUES
	('93ff24f2-d0b4-f3a3-c5bf-01692bf0b19b', 2, 3, '2019-02-26T23:33:08.2515404+01:00'),
	('9754a970-4984-7fa5-3c6d-016983817f3a', 1, 2, '2019-03-15T23:38:15.8666933+01:00'),
	('7aae9ba5-0ba0-18d5-a7d6-0169984decf5', 3, 1, '2019-03-20T00:33:57.6216236+01:00'),
	('898809ad-5bfa-077a-253f-0169eccccde0', 2, 1, '2019-04-05T11:20:38.8805832+02:00'),
	('82e42245-ce35-45d5-8cd8-b51f0107dacd', 2, 1003, '2026-12-13T16:00:39.8976417+00:00'),
	('4a82944e-b0ff-4c5d-8739-b51f011085d4', 2, 1007, '2026-12-13T16:32:13.5014432+00:00'),
	('00f83b80-c206-4445-84eb-b51f0111079a', 1007, 2, '2026-12-13T16:34:04.2411837+00:00'),
	('0f1b2906-a5ea-4852-afe9-b51f0112b569', 20001, 1007, '2026-12-13T16:40:11.0117248+00:00'),
	('5180027e-04c1-4691-9b2a-b51f0112de1d', 1007, 20001, '2026-12-13T16:40:45.7453813+00:00'),
	('e8264fa2-a1e0-4f63-a888-b51f0114a154', 3, 1007, '2026-12-13T16:47:10.7826526+00:00'),
	('f5606621-f5bc-43a2-9b43-b51f0114ab78', 3, 20001, '2026-12-13T16:47:19.4350681+00:00')
) s ([ID], [SampleFollowerID], [SampleFollowedID], [FollowDate])
	INNER JOIN @MemberID follower ON follower.[SampleID] = s.[SampleFollowerID]
	INNER JOIN @MemberID followed ON followed.[SampleID] = s.[SampleFollowedID]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[Follow] f WHERE f.[FollowerID] = follower.[ID] AND f.[FollowedID] = followed.[ID])
ORDER BY s.[FollowDate]

INSERT INTO [dbo].[Like] ([ID], [PostID], [MemberID], [LikeDate])
SELECT s.[ID], p.[ID], u.[ID], s.[LikeDate]
FROM (VALUES
	('f23125ec-580c-a595-6470-01692fca9de7', 2, 2, 3, '2019-02-27T17:30:01.7030482+01:00'),
	('38634fdf-4d73-7041-fae5-016938b7d4d9', 1002, 1, 2, '2019-03-01T11:06:05.5291670+01:00'),
	('1b0a5fef-c82e-2415-a0a7-01694975c644', 2003, 2, 1, '2019-03-04T17:07:29.0925160+01:00'),
	('c4398a8b-f740-f218-58f7-016953b1d12d', 3002, 1, 3, '2019-03-06T16:49:16.2051776+01:00'),
	('18a0f89a-e49d-4441-2516-016a35b8ac55', 5003, 1, 1003, '2019-04-19T15:10:56.3414257+02:00'),
	('e4d612fc-a3e1-ca88-a09c-016a31805508', 10003, 10005, 3, '2019-04-18T19:30:55.1121673+02:00'),
	('3c4d9a06-1179-45f4-883e-b51f0107efe4', 20001, 1003, 2, '2026-12-13T16:00:57.9287955+00:00'),
	('798d374d-6df0-4598-b412-b51f01162f37', 20002, 20003, 1007, '2026-12-13T16:52:50.3130027+00:00')
) s ([ID], [SampleID], [SamplePostID], [SampleMemberID], [LikeDate])
	INNER JOIN @PostID p ON p.[SampleID] = s.[SamplePostID]
	INNER JOIN @MemberID u ON u.[SampleID] = s.[SampleMemberID]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[Like] l WHERE l.[PostID] = p.[ID] AND l.[MemberID] = u.[ID])
ORDER BY s.[SampleID]

INSERT INTO [dbo].[Notification] ([ID], [SenderID], [RecipientID], [ReadByRecipient], [NotificationDate], [Kind], [PostID])
SELECT s.[ID], sender.[ID], recipient.[ID], s.[ReadByRecipient], s.[NotificationDate], s.[Kind], p.[ID]
FROM (VALUES
	('60921e48-5b21-b061-158a-0169525aa2e4', 1, 1, 2, 1, '2019-03-06T10:34:25.5086997+01:00', 2, 2),
	('b8db8a96-481a-e432-136d-016957e269c6', 1002, 1, 2, 1, '2019-03-07T12:20:49.8621949+01:00', 2, 2),
	('1e9f5c7a-256d-1b58-3a0e-016957e4ce9f', 1003, 1, 2, 1, '2019-03-07T12:23:26.7512792+01:00', 2, 2),
	('cad8b947-67e2-5a03-d03c-01695d1e315b', 1004, 3, 1, 1, '2019-03-08T12:44:13.6591069+01:00', 1, NULL),
	('830469fe-08ee-f024-97e8-01699be9aa5f', 2004, 1, 2, 1, '2019-03-20T17:22:55.8397809+01:00', 2, 2),
	('1934cf8a-c33f-387d-57dc-01699bea8c7c', 2005, 1, 2, 1, '2019-03-20T17:23:53.7246746+01:00', 2, 2),
	('a015b8f6-657d-2667-c44c-01699bea9830', 2006, 1, 2, 1, '2019-03-20T17:23:56.7202411+01:00', 2, 2),
	('a5836abc-6f49-c7e2-426a-01699bebfda2', 2007, 1, 2, 1, '2019-03-20T17:25:28.2260180+01:00', 2, 2),
	('a1e2b1ab-945a-adfb-ed4f-0169a00ef856', 3004, 1, 2, 0, '2019-03-21T12:42:09.4944389+01:00', 2, 2),
	('e7f39c62-39df-66e5-d52c-0169a00ef856', 3005, 1, 2, 1, '2019-03-21T12:42:09.4944389+01:00', 2, 2),
	('423b50dd-6744-545b-562d-0169a00effee', 3006, 1, 2, 1, '2019-03-21T12:42:11.4381371+01:00', 2, 2),
	('fc5e9bc8-b235-bf84-77ae-0169a00f0fc7', 3007, 1, 2, 1, '2019-03-21T12:42:15.4958474+01:00', 2, 2),
	('7560f357-d827-cf93-95ba-0169a00f1d41', 3008, 1, 2, 0, '2019-03-21T12:42:18.9453966+01:00', 2, 2),
	('8d6619e6-8c88-5616-85a2-0169de5cef0e', 3009, 1, 2, 0, '2019-04-02T16:03:46.3188284+02:00', 2, 2),
	('a285d30b-d6de-ed0a-0a3a-0169ecccd02f', 4009, 1, 2, 1, '2019-04-05T11:20:39.4717892+02:00', 2, 2),
	('ecd2fb32-8547-d001-f487-0169fd6f1a0a', 4010, 1, 2, 0, '2019-04-08T16:51:50.6667206+02:00', 3, 2),
	('85fe42ff-9421-7745-6383-0169fd75c405', 4011, 3, 2, 1, '2019-04-08T16:59:07.3977874+02:00', 1, NULL),
	('07deb8b7-4176-d978-68b3-0169fd766822', 4012, 3, 2, 1, '2019-04-08T16:59:49.4102772+02:00', 3, 2),
	('193c7cb7-3748-987f-5bd1-0169fd806a07', 4013, 1, 2, 1, '2019-04-08T17:10:45.2559725+02:00', 3, 2),
	('147ac4e5-2586-5ddc-bdca-016a35b8ad4d', 4017, 1, 1003, 1, '2019-04-19T15:10:56.5890046+02:00', 1, NULL),
	('b4fab779-f628-4b10-a4a8-016983818111', 10001, 1, 2, 1, '2019-03-15T23:38:16.3372935+01:00', 1, NULL),
	('f0f0a3e8-1e2b-23a2-9350-0169984dee3d', 10002, 3, 1, 0, '2019-03-20T00:33:57.9497268+01:00', 1, NULL),
	('4ab51bed-c4e0-ef84-a88a-016a31805612', 10003, 3, 1, 0, '2019-04-18T19:30:55.3781691+02:00', 2, 10005),
	('85291923-bd10-8dc2-ec33-01701ce1706b', 10004, 2, 1, 1, '2020-02-07T00:41:41.3552176+01:00', 1, NULL),
	('54c04744-5e8c-818d-980e-01a2702283e3', 20001, 2, 1003, 0, '2026-12-13T16:00:39.9103806+00:00', 1, NULL),
	('36de187e-fa41-8a4a-830a-01a27022ca4e', 20002, 2, 1003, 0, '2026-12-13T16:00:57.9346243+00:00', 2, 1003),
	('f92e7ba6-1c74-848f-8eb8-01a2703f68bd', 20003, 2, 1007, 1, '2026-12-13T16:32:13.5018986+00:00', 1, NULL),
	('1658fe16-c97e-86e9-90af-01a270404607', 20004, 2, 1007, 1, '2026-12-13T16:33:10.1518851+00:00', 3, 20001),
	('a82ffc92-f980-8b92-934a-01a270411952', 20005, 1007, 2, 0, '2026-12-13T16:34:04.2421410+00:00', 1, NULL),
	('3e20d773-aad3-8d5c-9310-01a27046b204', 20006, 20001, 1007, 1, '2026-12-13T16:40:11.0125182+00:00', 1, NULL),
	('10c81ed5-2e02-844e-96ee-01a2704739b1', 20007, 1007, 20001, 0, '2026-12-13T16:40:45.7456359+00:00', 1, NULL),
	('42cc8fb5-d998-8201-8970-01a2704c5679', 20008, 1007, 20001, 0, '2026-12-13T16:46:20.7938737+00:00', 3, 20002),
	('f447c967-ebee-892b-8a58-01a2704d19be', 20009, 3, 1007, 0, '2026-12-13T16:47:10.7827993+00:00', 1, NULL),
	('59f6919f-b11f-8e52-968c-01a2704d3b8b', 20010, 3, 20001, 0, '2026-12-13T16:47:19.4352362+00:00', 1, NULL),
	('4ee37493-6be9-8492-9175-01a2704eb54d', 20011, 3, 20001, 0, '2026-12-13T16:48:56.1419986+00:00', 3, 20002),
	('462d561f-8a01-8cc7-9dc0-01a27052480d', 20012, 1007, 20001, 0, '2026-12-13T16:52:50.3177695+00:00', 2, 20003)
) s ([ID], [SampleID], [SampleSenderID], [SampleRecipientID], [ReadByRecipient], [NotificationDate], [Kind], [SamplePostID])
	INNER JOIN @MemberID sender ON sender.[SampleID] = s.[SampleSenderID]
	INNER JOIN @MemberID recipient ON recipient.[SampleID] = s.[SampleRecipientID]
	LEFT JOIN @PostID p ON p.[SampleID] = s.[SamplePostID]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[Notification] n WHERE n.[SenderID] = sender.[ID] AND n.[RecipientID] = recipient.[ID] AND n.[Kind] = s.[Kind] AND n.[NotificationDate] = s.[NotificationDate])
ORDER BY s.[SampleID]

COMMIT TRANSACTION
