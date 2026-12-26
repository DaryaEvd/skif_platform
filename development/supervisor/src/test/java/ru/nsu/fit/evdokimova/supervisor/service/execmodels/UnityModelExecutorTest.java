package ru.nsu.fit.evdokimova.supervisor.service.execmodels;
import com.fasterxml.jackson.databind.ObjectMapper;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;
import ru.nsu.fit.evdokimova.supervisor.configuration.MainPaths;
import ru.nsu.fit.evdokimova.supervisor.service.runtime.ExperimentFiles;
import java.nio.file.*;
import java.util.*;
import static org.assertj.core.api.Assertions.*;
class UnityModelExecutorTest {
    @TempDir Path root;
    @Test void fractionalParametersPreservedAndBoundsChecked() {
        UnityModelExecutor.validateParameters(Map.of("angleDeg",15.5,"speedDegPerSec",7.75));
        for(double angle:new double[]{0,.005,.01,361,Double.NaN})
            assertThatThrownBy(()->UnityModelExecutor.validateParameters(Map.of("angleDeg",angle,"speedDegPerSec",7.75)))
                .isInstanceOf(IllegalArgumentException.class);
        for(double speed:new double[]{0,-1,36.1,Double.POSITIVE_INFINITY})
            assertThatThrownBy(()->UnityModelExecutor.validateParameters(Map.of("angleDeg",15.5,"speedDegPerSec",speed)))
                .isInstanceOf(IllegalArgumentException.class);
    }
    @Test void absentOrOldBuildIsRejectedWithoutLaunchingEditor() throws Exception {
        var paths=new MainPaths();paths.setProjectRoot(root);
        var executor=new UnityModelExecutor(paths,new ExperimentFiles(new ObjectMapper(),paths),new ModelCatalog(new ObjectMapper(),new org.springframework.core.io.ClassPathResource("model-catalog.json")));
        var model=new ru.nsu.fit.evdokimova.supervisor.model.ModelRequest();model.setModelId("model_05");
        assertThatThrownBy(()->executor.validatePackage(model)).hasMessageContaining("UNITY_BUILD_MISSING");
        Path build=root.resolve("models/model_05/Builds/ModelApi");Files.createDirectories(build);
        Files.writeString(build.resolve("model-api-build.json"),"{\"scenario\":\"old\",\"unityVersion\":\"2021\"}");
        assertThatThrownBy(()->executor.validatePackage(model)).hasMessageContaining("UNITY_BUILD_INVALID");
    }
    @Test void orientationAndAccumulatedRotationMustBeValid() throws Exception {
        var mapper=new ObjectMapper();
        var result=mapper.readTree("""
            {"angleDeg":15.5,"speedDegPerSec":7.75,"accumulatedRotationDeg":15.499,
             "remainingAngleDeg":0.001,"toleranceDeg":0.01,"orientationErrorDeg":0.001,
             "modelElapsedSeconds":2.01,"realElapsedSeconds":2.1,
             "initialLocalOrientation":{"x":0,"y":0,"z":0,"w":1},
             "finalLocalOrientation":{"x":0,"y":0,"z":0,"w":1}}
            """);
        UnityModelExecutor.validateUnityResult(result);
        ((com.fasterxml.jackson.databind.node.ObjectNode)result).put("accumulatedRotationDeg",0);
        assertThatThrownBy(()->UnityModelExecutor.validateUnityResult(result)).hasMessageContaining("RESULT_INVALID");
    }
    @Test void manifestMustMatchModelAndAllArtifactHashes() throws Exception {
        var mapper=new ObjectMapper();var paths=new MainPaths();paths.setProjectRoot(root);
        var executor=new UnityModelExecutor(paths,new ExperimentFiles(mapper,paths),new ModelCatalog(mapper,new org.springframework.core.io.ClassPathResource("model-catalog.json")));
        var model=new ru.nsu.fit.evdokimova.supervisor.model.ModelRequest();model.setModelId("model_05");
        Path project=root.resolve("models/model_05"),build=project.resolve("Builds/ModelApi");
        Files.createDirectories(build);Files.createDirectories(project.resolve("ProjectSettings"));Files.createDirectories(project.resolve("Packages"));
        var manifest=mapper.createObjectNode();manifest.put("modelId","model_05");manifest.put("buildId","fixture-only");
        manifest.put("scenario","phi-relative-v1");manifest.put("unityVersion","6000.5.5f1");manifest.put("subtarget","DedicatedServer");
        var sources=manifest.putObject("sources");var binaries=manifest.putObject("files");
        for(String name:List.of("Assets/Object/Script/UnityModelApi.cs","Assets/Object/Script/UnityServerMode.cs","Assets/Object/Script/UnityHttpServer.cs","Assets/Object/Script/MoveObj.cs","Assets/Object/Script/NewMoveComponent.cs","Assets/Object/Script/RayTarget.cs","Assets/Scenes/SampleScene.unity","Assets/Editor/BuildModelApi.cs")) {
            Path file=project.resolve(name);Files.createDirectories(file.getParent());Files.writeString(file,"verification fixture");sources.put(name,UnityModelExecutor.hash(file));
        }
        for(String name:List.of("model.x86_64","UnityPlayer.so","model_Data/Managed/Assembly-CSharp.dll")) {
            Path file=build.resolve(name);Files.createDirectories(file.getParent());Files.writeString(file,"verification fixture");binaries.put(name,UnityModelExecutor.hash(file));
        }
        Path saved=build.resolve("model-api-build.json");mapper.writeValue(saved.toFile(),manifest);
        executor.validatePackage(model);
        Files.writeString(build.resolve("UnityPlayer.so"),"changed");
        assertThatThrownBy(()->executor.validatePackage(model)).hasMessageContaining("binary hash mismatch");
        manifest.put("modelId","different-model");mapper.writeValue(saved.toFile(),manifest);
        assertThatThrownBy(()->executor.validatePackage(model)).hasMessageContaining("UNITY_BUILD_INVALID");
    }

}
