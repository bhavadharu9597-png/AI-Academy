FROM docker:27-cli
RUN apk add --no-cache python3
COPY runner.py /runner.py
ENTRYPOINT ["python3","/runner.py"]
