export const settingsForm = {
    components: [
        {
            id: 'med-follow-up-display',
            type: 'collapsiblePanel',
            propertyName: 'pnlMedFollowUp',
            label: 'MedStream Follow-Up Questions',
            parentId: 'root',
            version: 1,
            expandIconPosition: 'start',
            collapsible: 'header',
            collapsedByDefault: false,
            ghost: true,
            header: {
                id: 'med-follow-up-display-header',
                components: [],
            },
            content: {
                id: 'med-follow-up-display-content',
                components: [
                    {
                        id: 'med-follow-up-component-name',
                        type: 'textField',
                        propertyName: 'componentName',
                        componentName: 'componentName',
                        parentId: 'root',
                        label: 'Component Name',
                        validate: {
                            required: true,
                        },
                    },
                    {
                        id: 'med-follow-up-pathway-field',
                        type: 'textField',
                        propertyName: 'pathwayFieldName',
                        componentName: 'pathwayFieldName',
                        parentId: 'root',
                        label: 'Pathway Field',
                    },
                    {
                        id: 'med-follow-up-answers-field',
                        type: 'textField',
                        propertyName: 'answersFieldName',
                        componentName: 'answersFieldName',
                        parentId: 'root',
                        label: 'Answers Field',
                    },
                    {
                        id: 'med-follow-up-endpoint',
                        type: 'textField',
                        propertyName: 'questionsEndpoint',
                        componentName: 'questionsEndpoint',
                        parentId: 'root',
                        label: 'Questions Endpoint',
                    },
                ],
            },
        },
    ],
    formSettings: {
        layout: 'horizontal',
        colon: true,
        labelCol: {
            span: 8,
        },
        wrapperCol: {
            span: 16,
        },
    },
};
