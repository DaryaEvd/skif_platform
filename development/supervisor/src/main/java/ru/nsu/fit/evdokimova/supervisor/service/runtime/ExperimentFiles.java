package ru.nsu.fit.evdokimova.supervisor.service.runtime;

import com.fasterxml.jackson.databind.*;
import org.springframework.stereotype.Component;
import ru.nsu.fit.evdokimova.supervisor.configuration.MainPaths;
import java.io.*;
import java.nio.file.*;
import java.time.Instant;

@Component
public class ExperimentFiles {
    public final ObjectMapper mapper;
    public final Path root;
    public ExperimentFiles(ObjectMapper mapper, MainPaths paths) throws IOException {
        this.mapper = mapper;
        root = paths.getProjectRoot().toAbsolutePath().resolve(paths.getExperimentsRoot()).normalize();
        Files.createDirectories(root);
    }
    public Path experiment(long id) { return root.resolve(Long.toString(id)); }
    public synchronized void write(Path path, Object value) throws IOException { bytes(path, mapper.writeValueAsBytes(value)); }
    public synchronized void bytes(Path path, byte[] bytes) throws IOException {
        Files.createDirectories(path.getParent());
        Path temp = Files.createTempFile(path.getParent(), ".write-", ".tmp");
        try {
            Files.write(temp, bytes);
            Files.move(temp, path, StandardCopyOption.ATOMIC_MOVE, StandardCopyOption.REPLACE_EXISTING);
        } finally { Files.deleteIfExists(temp); }
    }
    public synchronized void append(Path path, String text) throws IOException {
        Files.createDirectories(path.getParent());
        Files.writeString(path, text + "\n", StandardOpenOption.CREATE, StandardOpenOption.APPEND);
    }
    public void event(Path experiment, String message) {
        try { append(experiment.resolve("events.log"), Instant.now() + " " + message); }
        catch (IOException e) { throw new UncheckedIOException(e); }
    }
    /** Freeze a complete-line prefix while append holds the same monitor; stream without loading history. */
    public synchronized org.springframework.core.io.Resource journalResource(Path path) throws IOException {
        long length=Files.size(path);
        return new org.springframework.core.io.AbstractResource() {
            @Override public String getDescription() {return path.toString();}
            @Override public long contentLength() {return length;}
            @Override public InputStream getInputStream() throws IOException {
                return new FilterInputStream(Files.newInputStream(path)) {
                    long remaining=length;
                    @Override public int read() throws IOException {
                        if(remaining==0) return -1;
                        int value=super.read();if(value!=-1) remaining--;return value;
                    }
                    @Override public int read(byte[] bytes,int offset,int size) throws IOException {
                        if(size==0) return 0;
                        if(remaining==0) return -1;
                        int count=in.read(bytes,offset,(int)Math.min(size,remaining));
                        if(count>0) remaining-=count;return count;
                    }
                    @Override public long skip(long count) throws IOException {
                        long skipped=in.skip(Math.min(count,remaining));remaining-=skipped;return skipped;
                    }
                };
            }
        };
    }
    public record JournalPage(java.util.List<JsonNode> items,long nextAfter,boolean hasMore) {}
    public synchronized JournalPage page(Path path,long after,int limit) throws IOException {
        var items=new java.util.ArrayList<JsonNode>();long cursor=after;boolean more=false;
        if(Files.exists(path)) try(var reader=Files.newBufferedReader(path)) {
            String line;
            while((line=reader.readLine())!=null) {
                JsonNode item=mapper.readTree(line);
                if(item.path("seq").asLong()<=after) continue;
                if(items.size()==limit) {more=true;break;}
                items.add(item);cursor=item.path("seq").asLong();
            }
        }
        return new JournalPage(java.util.List.copyOf(items),cursor,more);
    }
    public JsonNode read(Path path) throws IOException { return mapper.readTree(path.toFile()); }
}
