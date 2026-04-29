#!/bin/bash

# 后端运行时启动脚本
# 使用方法: ./start.sh [插件名称] [Debug|Release]
# 示例: ./start.sh                    # 直接运行，不构建
# 示例: ./start.sh FS.Falcon.AIAD     # 构建插件后运行
# 示例: ./start.sh FS.Falcon.AIAD Release  # 使用 Release 配置构建插件后运行

set -e  # 遇到错误立即退出

# 获取脚本所在目录的绝对路径
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"

# FS.Falcon.Runtime 项目路径
RUNTIME_DIR="$PROJECT_ROOT/src/framework/FS.Falcon.Runtime"
BUILD_SCRIPT="$SCRIPT_DIR/build-and-deploy.sh"

# 检查是否有参数
if [ $# -eq 0 ]; then
    # 不带参数：直接运行 FS.Falcon.Runtime
    echo "=========================================="
    echo "直接启动 FS.Falcon.Runtime"
    echo "=========================================="
    echo ""
    
    # 切换到运行时目录并运行
    cd "$RUNTIME_DIR"
    dotnet run
else
    # 带参数：先构建插件，然后运行
    PLUGIN_NAME=$1
    CONFIGURATION=${2:-Debug}
    
    echo "=========================================="
    echo "构建并启动"
    echo "插件名称: $PLUGIN_NAME"
    echo "配置: $CONFIGURATION"
    echo "=========================================="
    echo ""
    
    # 步骤 1: 执行构建脚本
    echo "步骤 1: 构建插件 $PLUGIN_NAME..."
    "$BUILD_SCRIPT" "$PLUGIN_NAME" "$CONFIGURATION"
    
    if [ $? -ne 0 ]; then
        echo "❌ 构建失败，终止启动"
        exit 1
    fi
    
    echo ""
    echo "步骤 2: 启动 FS.Falcon.Runtime..."
    echo ""
    
    # 步骤 2: 运行 FS.Falcon.Runtime
    cd "$RUNTIME_DIR"
    dotnet run
fi
