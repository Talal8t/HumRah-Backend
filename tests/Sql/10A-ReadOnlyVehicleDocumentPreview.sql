-- Read-only preview. No document values or private paths are returned.
IF DB_NAME() <> N'fyp_Humrah_Test' THROW 50000, 'Wrong catalog.', 1;
;WITH Matches AS (
 SELECT d.DocumentId,COUNT(v.VehicleId) AS Candidates
 FROM dbo.DriverDocument d LEFT JOIN dbo.Vehicle v ON v.UserId=d.UserId
 AND v.NormalizedRegistrationNumber=CONVERT(nvarchar(30),UPPER(REPLACE(REPLACE(LTRIM(RTRIM(d.DocumentNumber)),'-',''),' ','')))
 WHERE d.DocumentType='VEHICLE_REGISTRATION'
 GROUP BY d.DocumentId
)
SELECT COUNT(*) RegistrationDocuments,
 SUM(CASE WHEN Candidates=1 THEN 1 ELSE 0 END) UniqueCandidates,
 SUM(CASE WHEN Candidates=0 THEN 1 ELSE 0 END) Unmatched,
 SUM(CASE WHEN Candidates>1 THEN 1 ELSE 0 END) Ambiguous
FROM Matches;
SELECT COUNT(*) PhotosRequiringAssociationReview FROM dbo.DriverDocument
WHERE DocumentType IN ('VEHICLE_FRONT','VEHICLE_REAR','VEHICLE_SIDE');
