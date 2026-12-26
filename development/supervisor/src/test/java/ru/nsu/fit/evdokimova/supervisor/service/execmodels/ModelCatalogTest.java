package ru.nsu.fit.evdokimova.supervisor.service.execmodels;

import com.fasterxml.jackson.databind.ObjectMapper;
import org.junit.jupiter.api.Test;
import org.springframework.core.io.ClassPathResource;
import ru.nsu.fit.evdokimova.supervisor.model.*;
import java.nio.file.Path;
import static org.assertj.core.api.Assertions.*;

class ModelCatalogTest {
    ModelCatalog catalog() throws Exception {return new ModelCatalog(new ObjectMapper(),new ClassPathResource("model-catalog.json"));}
    @Test void identifierSelectsTechnologyAndArtifact() throws Exception {
        var c=catalog();var r=new ModelRequest();r.setModelId("model_05");c.resolve(r);
        assertThat(r.getLanguage()).isEqualTo(ModelLanguage.UNITY);
        assertThat(c.get(r.getModelId()).sourceRoot()).isEqualTo("models/model_05");
        assertThat(c.get("python").expectedImageId()).startsWith("sha256:");
        assertThat(c.get("python").sourceRoot()).isNull();
    }
    @Test void unknownModelsAndCallerSelectedArtifactsRejected() throws Exception {
        var c=catalog();
        assertThatThrownBy(()->c.get("model_03")).hasMessageContaining("Unknown modelId");
        var r=new ModelRequest();r.setModelId("model_05");r.setModelPath(Path.of("/tmp/arbitrary"));
        assertThatThrownBy(()->c.resolve(r)).hasMessageContaining("arbitrary paths forbidden");
        r.setModelPath(null);r.setLanguage(ModelLanguage.PYTHON);
        assertThatThrownBy(()->c.resolve(r)).hasMessageContaining("technology mismatch");
        r.setLanguage(null);r.setVersion("wrong");
        assertThatThrownBy(()->c.resolve(r)).hasMessageContaining("version mismatch");
    }
}
