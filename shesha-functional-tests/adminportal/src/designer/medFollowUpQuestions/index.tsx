import { QuestionCircleOutlined } from '@ant-design/icons';
import {
    IConfigurableFormComponent,
    IToolboxComponent,
    useHttpClient,
    useShaFormInstanceOrUndefined,
    validateConfigurableComponentSettings,
} from '@shesha-io/reactjs';
import { Alert, Card, Empty, Input, InputNumber, Radio, Select, Space, Spin, Typography } from 'antd';
import React, { useEffect, useState } from 'react';
import { settingsForm } from './settings';

interface IIntakeQuestion {
    questionKey: string;
    questionText: string;
    inputType: string;
    displayOrder: number;
    isRequired: boolean;
    answerOptions?: { value: string; label: string }[];
}

export interface IMedFollowUpQuestionsProps extends IConfigurableFormComponent {
    pathwayFieldName?: string;
    answersFieldName?: string;
    questionsEndpoint?: string;
}

const DEFAULT_PATHWAY_FIELD = 'pathwayKey';
const DEFAULT_ANSWERS_FIELD = 'followUpAnswers';
const DEFAULT_ENDPOINT = '';
const PATHWAY_STORAGE_KEY = 'medstream.patientIntake.pathwayKey';
const ANSWERS_STORAGE_KEY = 'medstream.patientIntake.followUpAnswers';
const QUESTIONS_STORAGE_KEY = 'medstream.patientIntake.followUpQuestions';

const toArray = (value: unknown): string[] => {
    if (Array.isArray(value)) return value.map((item) => String(item));
    if (value == null || value === '') return [];
    return [String(value)];
};

const toNumberValue = (value: unknown): number | null => {
    if (typeof value === 'number') return value;
    if (typeof value === 'string' && value.trim() !== '') {
        const numberValue = Number(value);
        return Number.isNaN(numberValue) ? null : numberValue;
    }

    return null;
};

const toTextValue = (value: unknown): string => {
    if (value == null) return '';
    if (typeof value === 'string') return value;
    if (typeof value === 'number' || typeof value === 'bigint' || typeof value === 'boolean') return String(value);
    return '';
};

const MedFollowUpQuestionsComponent: IToolboxComponent<IMedFollowUpQuestionsProps> = {
    type: 'medFollowUpQuestions',
    isInput: false,
    name: 'Med Follow-Up Questions',
    icon: <QuestionCircleOutlined />,
    Factory: ({ model }) => {
        const http = useHttpClient();
        const shaForm = useShaFormInstanceOrUndefined();
        const pathwayFieldName = model?.pathwayFieldName || DEFAULT_PATHWAY_FIELD;
        const answersFieldName = model?.answersFieldName || DEFAULT_ANSWERS_FIELD;
        const questionsEndpoint = model?.questionsEndpoint?.trim() || DEFAULT_ENDPOINT;

        const [questions, setQuestions] = useState<IIntakeQuestion[]>([]);
        const [loading, setLoading] = useState(false);
        const [error, setError] = useState<string>();
        const [refreshKey, setRefreshKey] = useState(0);
        const [formData, setFormData] = useState<Record<string, any>>({});
        const [answers, setAnswers] = useState<Record<string, unknown>>({});

        const pathwayKey = formData?.[pathwayFieldName]
            || formData?.selectedPathwayKey
            || formData?.extractionResult?.selectedPathwayKey
            || (typeof window === 'undefined' ? '' : window.sessionStorage.getItem(PATHWAY_STORAGE_KEY))
            || (typeof window === 'undefined' ? '' : window.localStorage.getItem(PATHWAY_STORAGE_KEY));
        useEffect(() => {
            const refreshFormData = () => {
                let nextFormData = shaForm?.getFieldsValue?.() ?? shaForm?.formData ?? {};
                const storedPathway = window.sessionStorage.getItem(PATHWAY_STORAGE_KEY)
                    || window.localStorage.getItem(PATHWAY_STORAGE_KEY);
                const nextAnswers = nextFormData?.[answersFieldName];
                let storedQuestions: IIntakeQuestion[] = [];
                const storedQuestionsJson = window.sessionStorage.getItem(QUESTIONS_STORAGE_KEY);
                if (storedQuestionsJson) {
                    try {
                        const parsedQuestions = JSON.parse(storedQuestionsJson);
                        storedQuestions = Array.isArray(parsedQuestions) ? parsedQuestions : [];
                    } catch {
                        storedQuestions = [];
                    }
                }

                if ((!nextFormData?.followUpQuestions || nextFormData.followUpQuestions.length === 0) && storedQuestions.length > 0) {
                    nextFormData = {
                        ...nextFormData,
                        followUpQuestions: storedQuestions,
                    };
                    shaForm?.setFieldsValue?.({
                        followUpQuestions: storedQuestions,
                    });
                }

                if (nextAnswers && Object.keys(nextAnswers).length > 0) {
                    setAnswers(nextAnswers);
                } else {
                    const storedAnswers = window.sessionStorage.getItem(ANSWERS_STORAGE_KEY);
                    if (storedAnswers) {
                        try {
                            const parsedAnswers = JSON.parse(storedAnswers);
                            setAnswers(parsedAnswers);
                            shaForm?.setFieldsValue?.({
                                [answersFieldName]: parsedAnswers,
                            });
                        } catch {
                            // Ignore corrupt browser state; the user can answer again.
                        }
                    }
                }

                setFormData((current) => {
                    const currentPathway = current?.[pathwayFieldName]
                        || current?.selectedPathwayKey
                        || current?.extractionResult?.selectedPathwayKey;
                    const nextPathway = nextFormData?.[pathwayFieldName]
                        || nextFormData?.selectedPathwayKey
                        || nextFormData?.extractionResult?.selectedPathwayKey
                        || storedPathway;
                    const currentAnswers = current?.[answersFieldName];
                    const currentQuestions = current?.followUpQuestions;
                    const nextQuestions = nextFormData?.followUpQuestions;

                    if (currentPathway === nextPathway && currentAnswers === nextAnswers && currentQuestions === nextQuestions) {
                        return current;
                    }

                    return {
                        ...nextFormData,
                        [pathwayFieldName]: nextPathway,
                    };
                });
            };

            refreshFormData();
            const interval = window.setInterval(refreshFormData, 500);

            return () => window.clearInterval(interval);
        }, [shaForm, pathwayFieldName, answersFieldName, refreshKey]);

        useEffect(() => {
            let cancelled = false;

            const loadQuestions = async () => {
                const preloadedQuestions = Array.isArray(formData?.followUpQuestions)
                    ? formData.followUpQuestions
                    : [];

                if (preloadedQuestions.length > 0) {
                    setQuestions(preloadedQuestions);
                    setError(undefined);
                    setLoading(false);
                    return;
                }

                if (!pathwayKey) {
                    setQuestions([]);
                    return;
                }

                if (!questionsEndpoint) {
                    setQuestions([]);
                    setError(undefined);
                    return;
                }

                setLoading(true);
                setError(undefined);

                try {
                    const response = await http.post(questionsEndpoint, {
                        pathwayKey,
                        primarySymptom: formData?.extractionResult?.extractedPrimarySymptoms?.[0],
                        freeText: formData?.freeTextSymptoms || '',
                        selectedSymptoms: formData?.selectedSymptoms || [],
                        extractedPrimarySymptoms: formData?.extractedPrimarySymptoms || [],
                        fallbackSummaryIds: formData?.fallbackSummaryIds || formData?.extractionResult?.fallbackSummaryIds || [],
                        useApcFallback: formData?.intakeMode === 'apc_fallback' || formData?.extractionResult?.intakeMode === 'apc_fallback',
                        answers: formData?.mappedInputValues || formData?.extractionResult?.mappedInputValues || {},
                    });
                    const result = response?.data?.result ?? response?.data;
                    const nextQuestions = result?.questionSet ?? [];

                    if (!cancelled) {
                        setQuestions(nextQuestions);
                        shaForm?.setFieldsValue?.({
                            followUpQuestions: nextQuestions,
                        });
                    }
                } catch (e: any) {
                    if (!cancelled) {
                        const details = e?.response?.data?.error?.details || e?.message || 'Unable to load follow-up questions.';
                        setError(details);
                    }
                } finally {
                    if (!cancelled) setLoading(false);
                }
            };

            loadQuestions();

            return () => {
                cancelled = true;
            };
        }, [http, pathwayKey, questionsEndpoint, formData]);

        const setAnswer = (questionKey: string, value: unknown) => {
            setAnswers((currentAnswers) => {
                const nextAnswers = {
                    ...currentAnswers,
                    [questionKey]: value,
                };

                shaForm?.setFieldsValue?.({
                    [answersFieldName]: nextAnswers,
                });
                window.sessionStorage.setItem(ANSWERS_STORAGE_KEY, JSON.stringify(nextAnswers));
                setFormData((current) => ({
                    ...current,
                    [answersFieldName]: nextAnswers,
                }));
                setRefreshKey((current) => current + 1);

                return nextAnswers;
            });
        };

        const renderQuestionInput = (question: IIntakeQuestion) => {
            const value = answers?.[question.questionKey];
            const inputType = (question.inputType || '').toLowerCase();

            if (inputType === 'boolean') {
                return (
                    <Radio.Group
                        value={value}
                        onChange={(event) => setAnswer(question.questionKey, event.target.value)}
                    >
                        <Radio.Button value={true}>Yes</Radio.Button>
                        <Radio.Button value={false}>No</Radio.Button>
                    </Radio.Group>
                );
            }

            if (inputType === 'number') {
                return (
                    <InputNumber
                        min={0}
                        value={toNumberValue(value)}
                        onChange={(nextValue) => setAnswer(question.questionKey, nextValue)}
                        style={{ width: '100%' }}
                    />
                );
            }

            if (inputType === 'multiselect') {
                return (
                    <Select
                        mode="tags"
                        value={toArray(value)}
                        onChange={(nextValue) => setAnswer(question.questionKey, nextValue)}
                        placeholder="Type and press enter"
                        options={question.answerOptions}
                        style={{ width: '100%' }}
                    />
                );
            }

            if (inputType === 'singleselect' || inputType === 'single_select') {
                return (
                    <Select
                        value={typeof value === 'string' ? value : undefined}
                        onChange={(nextValue) => setAnswer(question.questionKey, nextValue)}
                        placeholder="Select an option"
                        options={question.answerOptions}
                        style={{ width: '100%' }}
                    />
                );
            }

            return (
                <Input.TextArea
                    value={toTextValue(value)}
                    onChange={(event) => setAnswer(question.questionKey, event.target.value)}
                    autoSize={{ minRows: 2, maxRows: 5 }}
                />
            );
        };

        if (model.hidden) return null;

        if (!pathwayKey) {
            return (
                <Alert
                    type="info"
                    showIcon
                    message="Follow-up questions will appear after symptoms are described."
                />
            );
        }

        return (
            <Card title="A few follow-up questions" bordered>
                <Space direction="vertical" size="middle" style={{ width: '100%' }}>
                    <Typography.Text type="secondary">
                        These questions are based on the symptom pathway selected from the previous step.
                    </Typography.Text>

                    {loading && <Spin tip="Loading follow-up questions..." />}

                    {error && <Alert type="error" showIcon message="Could not load follow-up questions" description={error} />}

                    {!loading && !error && questions.length === 0 && (
                        <Empty description="No follow-up questions found for this pathway." />
                    )}

                    {!loading && !error && questions
                        .slice()
                        .sort((left, right) => left.displayOrder - right.displayOrder)
                        .map((question) => (
                            <Card key={question.questionKey} size="small" bordered>
                                <Space direction="vertical" size="small" style={{ width: '100%' }}>
                                    <Typography.Text strong>
                                        {question.questionText}
                                        {question.isRequired ? ' *' : ''}
                                    </Typography.Text>
                                    {renderQuestionInput(question)}
                                </Space>
                            </Card>
                        ))}
                </Space>
            </Card>
        );
    },
    settingsFormMarkup: settingsForm as any,
    validateSettings: (model) => validateConfigurableComponentSettings(settingsForm as any, model),
    initModel: (model) => ({
        pathwayFieldName: DEFAULT_PATHWAY_FIELD,
        answersFieldName: DEFAULT_ANSWERS_FIELD,
        questionsEndpoint: DEFAULT_ENDPOINT,
        ...model,
    }),
};

export default MedFollowUpQuestionsComponent;
