#!/bin/bash

# 编译并部署 app 目录下的插件项目到 FS.Falcon.Runtime 的 plugin 目录
# 使用方法: ./build-and-deploy.sh <项目名称> [Debug|Release]
# 示例: ./build-and-deploy.sh FS.Falcon.AIAD
# 示例: ./build-and-deploy.sh FS.Falcon.AIAD Release

set -e  # 遇到错误立即退出

# 检查参数
if [ $# -eq 0 ]; then
    echo "❌ 错误: 缺少项目名称参数"
    echo ""
    echo "使用方法:"
    echo "  ./build-and-deploy.sh <项目名称> [Debug|Release]"
    echo ""
    echo "示例:"
    echo "  ./build-and-deploy.sh FS.Falcon.AIAD"
    echo "  ./build-and-deploy.sh FS.Falcon.AIAD Release"
    echo ""
    exit 1
fi

# 获取参数
PROJECT_NAME=$1
CONFIGURATION=${2:-Debug}

# 验证配置参数
if [ "$CONFIGURATION" != "Debug" ] && [ "$CONFIGURATION" != "Release" ]; then
    echo "❌ 错误: 配置参数必须是 Debug 或 Release"
    exit 1
fi

echo "=========================================="
echo "编译并部署插件项目"
echo "项目名称: $PROJECT_NAME"
echo "配置: $CONFIGURATION"
echo "=========================================="

# 获取脚本所在目录的绝对路径
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"

# 项目路径
PROJECT_DIR="$SCRIPT_DIR/$PROJECT_NAME"
PROJECT_FILE="$PROJECT_DIR/$PROJECT_NAME.csproj"
RUNTIME_OUTPUT_DIR="$PROJECT_ROOT/src/framework/FS.Falcon.Runtime/bin/$CONFIGURATION/net10.0"
PLUGIN_DIR="$RUNTIME_OUTPUT_DIR/plugin"

# 编译输出路径
PROJECT_OUTPUT_DIR="$PROJECT_DIR/bin/$CONFIGURATION/net10.0"
PROJECT_DLL="$PROJECT_OUTPUT_DIR/$PROJECT_NAME.dll"

# 验证项目目录是否存在
if [ ! -d "$PROJECT_DIR" ]; then
    echo "❌ 错误: 项目目录不存在: $PROJECT_DIR"
    exit 1
fi

# 验证项目文件是否存在
if [ ! -f "$PROJECT_FILE" ]; then
    echo "❌ 错误: 项目文件不存在: $PROJECT_FILE"
    exit 1
fi

echo ""
echo "步骤 1: 编译 $PROJECT_NAME 项目..."
echo "项目路径: $PROJECT_FILE"
echo "输出目录: $PROJECT_OUTPUT_DIR"
echo ""

# 编译项目
dotnet build "$PROJECT_FILE" -c "$CONFIGURATION" --no-incremental

if [ $? -ne 0 ]; then
    echo "❌ 编译失败！"
    exit 1
fi

echo ""
echo "✅ 编译成功！"
echo ""

# 检查 DLL 文件是否存在
if [ ! -f "$PROJECT_DLL" ]; then
    echo "❌ 错误: 找不到编译输出文件: $PROJECT_DLL"
    exit 1
fi

echo "步骤 2: 创建 plugin 目录..."
# 创建 plugin 目录（如果不存在）
mkdir -p "$PLUGIN_DIR"

if [ $? -ne 0 ]; then
    echo "❌ 创建 plugin 目录失败！"
    exit 1
fi

echo "✅ Plugin 目录已创建: $PLUGIN_DIR"
echo ""

echo "步骤 3: 复制 $PROJECT_NAME.dll 到 plugin 目录..."
# 复制 DLL 文件
cp "$PROJECT_DLL" "$PLUGIN_DIR/"

if [ $? -ne 0 ]; then
    echo "❌ 复制 DLL 文件失败！"
    exit 1
fi

echo "✅ DLL 文件已复制: $PLUGIN_DIR/$PROJECT_NAME.dll"
echo ""

echo "步骤 4: 复制 DbScript 目录到 plugin 目录..."
# 检查 DbScript 目录是否存在
DBSCRIPT_SOURCE_DIR="$PROJECT_DIR/DbScript"
if [ -d "$DBSCRIPT_SOURCE_DIR" ]; then
    # 复制整个 DbScript 目录到 plugin 目录
    # 这样每个插件的脚本都会在 plugin/DbScript/{DatabaseType}/ 下
    DBSCRIPT_TARGET_DIR="$PLUGIN_DIR/DbScript"
    mkdir -p "$DBSCRIPT_TARGET_DIR"
    
    # 清理旧脚本，避免重命名/删除脚本后旧文件仍残留在 plugin 目录导致启动时执行到“过期脚本”
    # 典型问题：旧的 020_1_* 迁移脚本残留，按文件名排序会在 020_AdCampaigns.sql 之前执行，从而报 no such table
    rm -rf "$DBSCRIPT_TARGET_DIR"/* 2>/dev/null || true
    cp -r "$DBSCRIPT_SOURCE_DIR"/* "$DBSCRIPT_TARGET_DIR/" 2>/dev/null || true
    
    if [ $? -eq 0 ]; then
        echo "✅ DbScript 目录已复制: $DBSCRIPT_TARGET_DIR"
    else
        echo "⚠️  警告: 复制 DbScript 目录时出现问题，但继续执行..."
    fi
else
    echo "ℹ️  信息: 项目中没有 DbScript 目录，跳过"
fi
echo ""

echo "=========================================="
echo "✅ 部署完成！"
echo "=========================================="
echo "插件位置: $PLUGIN_DIR/$PROJECT_NAME.dll"
if [ -d "$DBSCRIPT_SOURCE_DIR" ]; then
    echo "脚本目录: $PLUGIN_DIR/DbScript/"
fi
echo ""

