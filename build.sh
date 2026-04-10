#!/bin/bash

# Time Tracker .NET 10 Build and Install Script

echo "Building Time Tracker .NET 10 Console Application..."

# Build the project
dotnet build --configuration Release

if [ $? -ne 0 ]; then
    echo "Build failed!"
    exit 1
fi

echo ""
echo "Build successful!"
echo ""
echo "You can now run the application with:"
echo "  dotnet run -- [command] [options]"
echo ""
echo "Or publish it for release:"
echo "  dotnet publish --configuration Release --output ./dist"
echo ""
echo "Try the following commands to get started:"
echo "  dotnet run -- --help"
echo "  dotnet run -- init MyProject"
echo "  dotnet run -- start"
echo "  dotnet run -- current"
echo "  dotnet run -- stop"
