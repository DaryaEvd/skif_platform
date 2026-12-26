package ru.nsu.fit.evdokimova.supervisor.service.execmodels;

import com.fasterxml.jackson.databind.ObjectMapper;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.core.io.Resource;
import org.springframework.stereotype.Component;
import ru.nsu.fit.evdokimova.supervisor.model.*;
import java.io.IOException;
import java.nio.file.Path;
import java.util.*;

/** Administrator-owned deployment catalogue. API fields are assertions, never artifact locations. */
@Component
public class ModelCatalog {
    public record Definition(String modelId, ModelLanguage technology, String version, String launch,
            String sourceRoot, String buildDirectory, String dockerfile, String image,
            String expectedImageId, String legacyPath, String scenario, String unityVersion) {}
    private final Map<String,Definition> models;
    public ModelCatalog(ObjectMapper mapper,
            @Value("${supervisor.models.catalog:classpath:model-catalog.json}") Resource resource) throws IOException {
        Map<String,Definition> entries=new LinkedHashMap<>();
        try(var in=resource.getInputStream()) {
            for(Definition d:mapper.readValue(in,Definition[].class)) {
                if(d.modelId()==null || d.technology()==null || !"docker-http-v1".equals(d.launch())
                    || d.image()==null || d.version()==null
                    || (d.technology()==ModelLanguage.UNITY && (d.sourceRoot()==null || d.buildDirectory()==null || d.scenario()==null || d.unityVersion()==null))
                    || (d.technology()!=ModelLanguage.UNITY && (d.expectedImageId()==null || d.dockerfile()!=null))
                    || entries.putIfAbsent(d.modelId(),d)!=null)
                    throw new IOException("Invalid model catalogue entry: "+d.modelId());
            }
        }
        models=Map.copyOf(entries);
    }
    public Definition get(String id) {
        Definition d=models.get(id);
        if(d==null) throw new IllegalArgumentException("Unknown modelId: "+id);
        return d;
    }
    public void resolve(ModelRequest request) {
        Definition d=get(request.getModelId());
        if(request.getLanguage()!=null && request.getLanguage()!=d.technology())
            throw new IllegalArgumentException("Model technology mismatch for "+d.modelId());
        if(request.getVersion()!=null && !request.getVersion().equals(d.version()))
            throw new IllegalArgumentException("Model version mismatch for "+d.modelId());
        if(request.getModelPath()!=null && !request.getModelPath().toString().equals(d.legacyPath()))
            throw new IllegalArgumentException("modelPath is a deprecated catalogue assertion; arbitrary paths forbidden");
        request.setLanguage(d.technology()); request.setVersion(d.version());
        request.setModelPath(d.legacyPath()==null?null:Path.of(d.legacyPath()));
    }
}
