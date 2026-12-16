docker build -t unity-webgl-app .
docker rm -f my-unity-game
docker run -d -p 8080:80 --name my-unity-game unity-webgl-app
docker logs my-unity-game 
