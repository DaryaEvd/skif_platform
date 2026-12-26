package ru.nsu.fit.evdokimova.supervisor.service.execmodels;
import org.springframework.stereotype.Component;
import ru.nsu.fit.evdokimova.supervisor.configuration.MainPaths;
import ru.nsu.fit.evdokimova.supervisor.model.ModelLanguage;
import ru.nsu.fit.evdokimova.supervisor.service.runtime.ExperimentFiles;
@Component
public class PythonModelExecutor extends AbstractDockerModelExecutor {
    public PythonModelExecutor(MainPaths paths, ExperimentFiles files, ModelCatalog catalog) { super(paths,files,catalog); }
    @Override public boolean supports(ModelLanguage language) { return language==ModelLanguage.PYTHON; }
}
