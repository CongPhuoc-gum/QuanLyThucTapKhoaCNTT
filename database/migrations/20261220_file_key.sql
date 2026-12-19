-- Object key cho MinIO/S3 (khi Storage:Provider=Minio); de trong thi file nam o cot du_lieu (bytea) nhu hien tai.
ALTER TABLE bieu_mau
    ADD COLUMN IF NOT EXISTS file_key VARCHAR(500);

ALTER TABLE bai_nop
    ADD COLUMN IF NOT EXISTS file_key VARCHAR(500);
