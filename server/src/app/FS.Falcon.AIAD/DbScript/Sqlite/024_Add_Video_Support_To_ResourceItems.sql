-- 为 ResourceItems 表添加视频相关字段
ALTER TABLE ResourceItems ADD COLUMN VideoUrl TEXT;
ALTER TABLE ResourceItems ADD COLUMN VideoThumbnailUrl TEXT;
ALTER TABLE ResourceItems ADD COLUMN VideoDuration INTEGER; -- 视频时长（秒）
ALTER TABLE ResourceItems ADD COLUMN VideoFormat TEXT; -- 视频格式：mp4, webm等
ALTER TABLE ResourceItems ADD COLUMN VideoSize INTEGER; -- 视频大小（字节）
ALTER TABLE ResourceItems ADD COLUMN VideoWidth INTEGER; -- 视频宽度
ALTER TABLE ResourceItems ADD COLUMN VideoHeight INTEGER; -- 视频高度
